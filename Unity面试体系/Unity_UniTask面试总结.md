# Unity UniTask 面试总结

> 当前Chaos Kitchen（Unity 2022.3.62f1）的 `Packages/manifest.json` 尚未安装UniTask。本篇先用于理解和面试；真正开始在工程中编写UniTask代码前，再通过UPM固定具体版本安装，避免为了学习概念立即修改项目依赖。

## Unity项目最小学习范围

只做Unity项目时，优先掌握以下四点即可：

1. async方法会立即执行，遇到第一个尚未完成的await才暂停；
2. await本身不创建线程，UniTask的Delay/Yield等主要由Unity PlayerLoop推进；
3. 异步流程应接收CancellationToken，并在GameObject销毁时取消；Unity 2022.2+的MonoBehaviour可直接使用 `destroyCancellationToken`；
4. 业务链内部继续await，只有void生命周期或按钮等顶层入口才Forget，并确保异常被观察或记录。

最小模板：

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class AsyncExample : MonoBehaviour
{
    private void Start()
    {
        InitializeAsync(destroyCancellationToken)
            .Forget(Debug.LogException);
    }

    private async UniTask InitializeAsync(
        CancellationToken token)
    {
        Debug.Log("开始");

        await UniTask.Delay(
            TimeSpan.FromSeconds(1),
            cancellationToken: token
        );

        Debug.Log("一秒后继续");
    }
}
```

### 一个可以直接使用的按钮等待示例

下面的组件实现：点击按钮后禁用按钮，等待两秒，把文本改为“执行完成”，最后恢复按钮。如果等待过程中当前物体被销毁，任务会通过 `destroyCancellationToken` 取消。

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class UniTaskButtonExample : MonoBehaviour
{
    [SerializeField] private Button startButton;
    [SerializeField] private Text statusText;

    private void Awake()
    {
        startButton.onClick.AddListener(OnStartClicked);
    }

    private void OnDestroy()
    {
        if (startButton != null)
            startButton.onClick.RemoveListener(OnStartClicked);
    }

    // Button监听函数必须是void，所以它只负责启动顶层异步流程。
    private void OnStartClicked()
    {
        RunAsync(destroyCancellationToken)
            .Forget(Debug.LogException);
    }

    private async UniTask RunAsync(CancellationToken token)
    {
        startButton.interactable = false;
        statusText.text = "等待两秒……";

        try
        {
            // 方法在这里暂停，但Unity主线程不会被阻塞。
            await UniTask.Delay(
                TimeSpan.FromSeconds(2),
                cancellationToken: token
            );

            statusText.text = "执行完成";
        }
        catch (OperationCanceledException)
        {
            Debug.Log("物体已销毁，异步流程取消");
        }
        finally
        {
            if (startButton != null)
                startButton.interactable = true;
        }
    }
}
```

使用步骤：

1. 项目安装UniTask后创建该脚本并挂到一个GameObject上；
2. 在Inspector中把Button和Text拖到对应字段；
3. 运行游戏并点击按钮；
4. `OnStartClicked`调用异步方法，`RunAsync`立即执行到第一个未完成的await；
5. `UniTask.Delay`由PlayerLoop等待约两秒，完成后回到await下一行继续执行；
6. `.Forget(Debug.LogException)`表示这个顶层void入口不等待返回结果，但仍把未处理异常交给Debug记录。

这个例子没有创建新线程。它只是让当前异步方法在等待期间暂停，把主线程执行权还给Unity，后续由PlayerLoop恢复。

### 使用 `UniTask<T>` 返回异步结果

协程通常要通过回调或共享字段传出结果；UniTask可以直接使用 `UniTask<T>` 和 `return`：

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class UniTaskLoadExample : MonoBehaviour
{
    private void Start()
    {
        InitializeAsync(destroyCancellationToken)
            .Forget(Debug.LogException);
    }

    private async UniTask InitializeAsync(CancellationToken token)
    {
        GameObject prefab = await LoadPrefabAsync(
            "Player",
            token
        );

        Instantiate(prefab);
    }

    private async UniTask<GameObject> LoadPrefabAsync(
        string resourcesPath,
        CancellationToken token)
    {
        ResourceRequest request =
            Resources.LoadAsync<GameObject>(resourcesPath);

        await request.WithCancellation(token);

        GameObject prefab = request.asset as GameObject;

        if (prefab == null)
        {
            throw new InvalidOperationException(
                $"资源加载失败：{resourcesPath}"
            );
        }

        return prefab;
    }
}
```

执行关系：

```text
InitializeAsync调用LoadPrefabAsync
    ↓
LoadPrefabAsync提交Resources异步加载并暂停
    ↓
资源加载完成，return prefab
    ↓
外层await取得GameObject
    ↓
Instantiate(prefab)
```

`UniTask`相当于异步的void流程，`UniTask<T>`相当于将来会得到T结果的异步流程。这里的 `return prefab` 会完成 `UniTask<GameObject>`，外层 `await` 表达式最终得到这个GameObject；它不是立即同步返回。

### 使用 `UniTask.WhenAll` 并发等待多个任务

连续await是串行等待：

```csharp
await LoadConfigAsync(token);
await LoadPlayerAsync(token);
await LoadSceneAsync(token);
```

必须等第一个完成才调用第二个。如果三个任务彼此没有依赖，可以先全部启动，再一次等待：

```csharp
private async UniTask InitializeAsync(CancellationToken token)
{
    UniTask configTask = LoadConfigAsync(token);
    UniTask playerTask = LoadPlayerAsync(token);
    UniTask sceneTask = LoadSceneAsync(token);

    await UniTask.WhenAll(
        configTask,
        playerTask,
        sceneTask
    );

    Debug.Log("全部初始化完成");
}

private async UniTask LoadConfigAsync(CancellationToken token)
{
    await UniTask.Delay(1000, cancellationToken: token);
    Debug.Log("配置完成");
}

private async UniTask LoadPlayerAsync(CancellationToken token)
{
    await UniTask.Delay(2000, cancellationToken: token);
    Debug.Log("玩家资源完成");
}

private async UniTask LoadSceneAsync(CancellationToken token)
{
    await UniTask.Delay(3000, cancellationToken: token);
    Debug.Log("场景完成");
}
```

上面三个任务约在同一时间开始等待，因此总等待时间接近最慢任务的3秒，而不是 `1 + 2 + 3 = 6` 秒。它们仍可在Unity主线程的PlayerLoop中交错推进，不代表创建了三个线程。

需要返回值时也可以组合：

```csharp
private async UniTask LoadDataAsync(CancellationToken token)
{
    UniTask<int> scoreTask = LoadScoreAsync(token);
    UniTask<string> nameTask = LoadNameAsync(token);

    (int score, string playerName) =
        await UniTask.WhenAll(scoreTask, nameTask);

    Debug.Log($"{playerName}：{score}");
}
```

选择原则：存在前后依赖时使用连续await；互不依赖且允许同时进行时使用WhenAll。WhenAll中的任一任务失败会让组合等待抛出异常，但不会天然强制停止其他已经启动的任务；需要统一取消时，应让它们共享可取消的Token并按业务主动触发取消。

当前阶段不优先学习AsyncEnumerable、Channel、ReactiveProperty、自定义PlayerLoopTiming、线程池切换和复杂超时控制器；等真实项目出现对应需求再补。

## 1. UniTask 是什么

UniTask 是 Cysharp 为 Unity 设计的轻量级异步库。它让 Unity 的 `AsyncOperation`、资源加载、网络请求和按帧等待等操作可以使用 `async/await` 编写。

它的主要价值：

- 使用顺序代码表达异步流程，减少多层回调和复杂协程嵌套；
- `UniTask`、`UniTask<T>` 采用结构体和自定义异步方法构建器，重点降低 `Task` 在 Unity 高频场景中的分配；
- 将 `Delay`、`Yield`、`NextFrame` 等等待接入 Unity `PlayerLoop`；
- 可以直接等待 Unity 的 `AsyncOperation`、`ResourceRequest`、`UnityWebRequestAsyncOperation` 等对象；
- 提供取消、超时、并发组合、进度和任务追踪等工程能力。

不要把 UniTask 说成“多线程库”。它的帧等待和任务恢复主要由 Unity `PlayerLoop` 驱动；只有底层异步 API 自己使用线程，或代码明确切换到线程池时，才涉及后台线程。

---

## 2. async、await、Forget 和 CancellationToken 分别做什么

```text
async                 允许方法内部使用 await，并由编译器生成异步状态机
await                 等待对象未完成时，保存状态并暂停当前方法；完成后恢复
Forget                调用者不等待这个 UniTask 的最终完成
CancellationToken     向异步流程传递“请求取消”的信号
异步加载 API           真正提交资源、网络或场景异步操作
```

它们不是一回事：

- `await` 不会自动创建线程；
- `.Forget()` 不会把同步代码变成异步代码；
- `CancellationToken` 与 `.Forget()` 没有从属关系；
- `CancellationToken` 是协作式取消，不是强行杀死方法或线程；
- 真正执行加载的是 `Resources.LoadAsync`、Addressables、AssetBundle 等 API，不是 `await`。

### 2.1 async 方法什么时候开始执行

```csharp
private void Start()
{
    Debug.Log("1");
    AttackAsync(destroyCancellationToken).Forget();
    Debug.Log("4");
}

private async UniTask AttackAsync(CancellationToken token)
{
    Debug.Log("2");
    await UniTask.Delay(1000, cancellationToken: token);
    Debug.Log("3");
}
```

通常输出：

```text
1
2
4
等待约一秒后
3
```

调用异步方法后，它会立即在当前线程开始执行，一直执行到第一个“尚未完成的 `await`”才暂停并返回。因此，第一个 `await` 之前的耗时代码仍然会卡住当前帧。

### 2.2 await 的本质顺序

看到：

```csharp
GameObject prefab = await LoadPrefabAsync();
```

可以理解为：

```text
1. 先调用 LoadPrefabAsync()
2. 取得它返回的 UniTask<GameObject>
3. 如果已经完成，直接取结果并继续
4. 如果尚未完成，保存当前执行位置和局部变量，然后暂时退出
5. 任务完成后，由调度机制恢复 await 后面的代码
```

`await` 不是负责执行后面的函数，而是负责观察这个函数返回的“可等待对象”何时完成。

---

## 3. 资源异步加载的完整执行链

```csharp
private void Start()
{
    Debug.Log("1. 外层开始");
    LoadPlayerAsync(destroyCancellationToken).Forget();
    Debug.Log("3. 外层继续");
}

private async UniTask LoadPlayerAsync(CancellationToken token)
{
    Debug.Log("2. 提交加载请求");

    ResourceRequest request =
        Resources.LoadAsync<GameObject>("Player");

    await request.WithCancellation(token);

    GameObject prefab = request.asset as GameObject;
    Debug.Log("4. 加载完成");
    Instantiate(prefab);
}
```

执行过程：

```text
Unity 主线程
    调用 LoadPlayerAsync
    → 调用 Resources.LoadAsync，向 Unity 提交加载请求
    → await 发现请求尚未完成，保存状态并暂停内层方法
    → 返回未完成的 UniTask
    → Forget 表示外层不等待
    → Start 继续执行

Unity 引擎加载系统
    后台读取、解压、处理部分资源数据
    → 需要时在主线程进行 Unity 对象集成、上传等工作
    → ResourceRequest 标记为完成

UniTask / PlayerLoop
    收到完成状态
    → 通常在 Unity 主线程恢复 await 后面的业务代码
    → 读取 request.asset
    → Instantiate
```

因此需要准确回答：

> Unity 引擎本身有加载线程、渲染线程、Job Worker 等多个线程；Unity 脚本的主要业务逻辑和大部分 Unity API 通常运行在主线程。资源异步加载底层可能使用后台加载线程，但 `await` 本身不创建线程，它只负责暂停和恢复代码。

### 3.1 Forget 后内层为什么不会消失

编译器生成的异步状态机会保存：

- 当前执行到哪个 `await`；
- 需要跨 `await` 保存的局部变量；
- `await` 后面要继续执行的代码；
- 最终结果、异常或取消状态。

`.Forget()` 只是放弃由当前调用者继续 `await` 这个结果，并不会删除已经登记的异步状态机。

---

## 4. UniTask、Task、协程和 Unity Awaitable 的区别

| 方案 | 主要用途 | 调度/线程特点 | 结果与异常 | 典型特点 |
|---|---|---|---|---|
| Coroutine | 延时、逐帧、简单流程 | 通常由主线程推进 | 不擅长直接返回结果，异常组合较弱 | Unity 原生、直观 |
| `Task` | 通用 .NET 异步 | 可能涉及同步上下文或线程池 | `Task<T>`、异常和组合能力成熟 | 在 Unity 高频按帧场景可能偏重 |
| `UniTask` | Unity 游戏异步流程 | 主要接入 PlayerLoop，也可显式切线程池 | 支持结果、异常、取消和组合 | 轻量、Unity API 适配丰富 |
| `UnityEngine.Awaitable` | 新版 Unity 官方异步 | 与 Unity PlayerLoop/引擎 API 集成 | 支持返回结果和取消 | 官方内置，但组合与生态能力少于 UniTask |

工程中不必强行二选一：

- 简单动画时序、少量等待可以继续使用协程；
- 资源、网络、登录、场景切换、UI 初始化等有返回值、错误、取消和组合需求的流程适合 UniTask；
- Unity 6 新项目可以评估官方 `Awaitable`；已有 UniTask 工程无需仅因为出现 Awaitable 就立刻迁移。

### 4.1 UniTask能否完全替代协程

从能力覆盖看，绝大多数常见协程都可以改写为UniTask：

```text
yield return null                  → await UniTask.NextFrame()
WaitForSeconds                     → await UniTask.Delay(...)
WaitUntil/WaitWhile                → UniTask.WaitUntil/WaitWhile
等待AsyncOperation                 → 直接await或ToUniTask/WithCancellation
回调传结果                         → UniTask<T>
StopCoroutine                      → CancellationToken
```

但工程中没有必要把“可以替代”变成“必须全部替代”：

- 简单逐帧动画、短时序和已有稳定协程代码继续使用IEnumerator通常更直观；
- Coroutine是Unity内置能力，UniTask是额外包依赖，当前Chaos Kitchen尚未安装；
- 某些Unity测试、旧插件和现有API直接要求IEnumerator；
- 协程在挂载GameObject停用或MonoBehaviour销毁时停止，而仅使用 `destroyCancellationToken` 的UniTask只在销毁时取消；如果需要OnDisable即取消，必须自行创建并管理禁用生命周期Token；
- `UniTask.Yield()`不保证严格下一帧，与 `yield return null` 精确对照时使用 `UniTask.NextFrame()`；
- 改写后必须重新确认恢复时机、取消、异常和资源释放语义，而不是机械替换关键字。

选型建议：简单且无返回值/异常组合需求的时序使用协程即可；资源、网络、场景加载、初始化链等需要返回值、异常传播、组合等待和取消的流程更适合UniTask。一个项目可以同时使用两者。

---

## 5. 常见返回类型和调用规则

### 5.1 UniTask

没有业务返回值，但调用者可以等待完成：

```csharp
private async UniTask InitializeAsync(CancellationToken token)
{
    await UniTask.DelayFrame(1, cancellationToken: token);
}
```

### 5.2 UniTask<T>

异步返回结果：

```csharp
private async UniTask<GameObject> LoadPlayerAsync(CancellationToken token)
{
    ResourceRequest request = Resources.LoadAsync<GameObject>("Player");
    await request.WithCancellation(token);

    return request.asset as GameObject;
}
```

调用者可以直接拿到结果：

```csharp
GameObject prefab = await LoadPlayerAsync(token);
```

### 5.3 Forget

只在“流程入口确实不需要等待”时使用，例如按钮事件或普通 `void` 生命周期函数：

```csharp
private void OnLoadButtonClick()
{
    LoadAndShowAsync(destroyCancellationToken)
        .Forget(Debug.LogException);
}
```

业务链内部尽量继续 `await`：

```csharp
private async UniTask LoadAndShowAsync(CancellationToken token)
{
    GameObject prefab = await LoadPlayerAsync(token);
    ShowPlayer(prefab);
}
```

如果每一层都 `.Forget()`，上层就难以等待完成、接收返回值、处理异常和统一取消。

### 5.4 UniTaskVoid 和 async void

- 普通业务方法优先返回 `UniTask` 或 `UniTask<T>`；
- 完全不需要被等待的顶层入口可以考虑 `UniTaskVoid`，也可以使用 `UniTask + Forget`；
- 尽量避免 `async void`，因为调用者无法等待它，异常处理也不属于 UniTask 的正常任务链；
- 给 Unity 事件绑定异步 Lambda 时，可使用 `UniTask.UnityAction` 等适配方法。

---

## 6. PlayerLoop 等待 API

常见对应关系：

```csharp
await UniTask.NextFrame(token);               // 保证下一帧恢复
await UniTask.Yield();                        // 下一个指定 PlayerLoop 时机恢复
await UniTask.DelayFrame(10, cancellationToken: token);
await UniTask.Delay(1000, cancellationToken: token);
await UniTask.WaitUntil(() => isReady, cancellationToken: token);
await UniTask.WaitWhile(() => isLoading, cancellationToken: token);
await UniTask.WaitForFixedUpdate(token);

// Unity 2023.1 及之后
await UniTask.WaitForEndOfFrame();

// 更早版本需要传入一个 MonoBehaviour 作为协程运行器
await UniTask.WaitForEndOfFrame(this);
```

注意：

- `UniTask.Yield()` 不保证一定到下一帧；如果后续指定的 `PlayerLoopTiming` 在当前帧还没到，可能同帧恢复；
- 需要严格模拟 `yield return null` 时，使用 `UniTask.NextFrame()`；
- `Delay` 默认受时间缩放影响，需要忽略 `Time.timeScale` 时设置对应参数；
- `PlayerLoopTiming.Update` 与协程的恢复位置并非完全相同，涉及输入、UI 或生命周期顺序时应明确时机；
- CPU 密集循环即使写在 `async UniTask` 中也会阻塞主线程，除非主动分帧或明确切换线程。

---

## 7. CancellationToken 与生命周期

### 7.1 Token 是取消信号

```csharp
private async UniTask PlayEffectAsync(CancellationToken token)
{
    await UniTask.Delay(3000, cancellationToken: token);
    effect.SetActive(false);
}
```

只有异步操作接收并检查这个 Token，取消才会生效：

```csharp
await UniTask.Delay(3000); // 没传 token，不受该 token 控制
```

同步耗时循环也不会因为外部 `Cancel()` 自动停止：

```csharp
for (int i = 0; i < count; i++)
{
    token.ThrowIfCancellationRequested();
    CalculateOneItem(i);
}
```

### 7.2 Token 应从入口传到最深层

```csharp
private async UniTask LoginAsync(CancellationToken token)
{
    PlayerData data = await RequestPlayerDataAsync(token);
    await LoadLobbyAsync(data, token);
}
```

推荐把 `CancellationToken token` 放在异步方法参数的最后，并沿调用链继续传递。

### 7.3 绑定 GameObject 销毁

Unity 2022.2 及之后：

```csharp
await InitializeAsync(destroyCancellationToken);
```

较旧 Unity 或需要 UniTask 扩展时：

```csharp
await InitializeAsync(this.GetCancellationTokenOnDestroy());
```

对象销毁时 Token 发出取消请求，可避免异步恢复后继续访问已销毁对象。

### 7.4 销毁取消与禁用取消不是一回事

对象池中的 GameObject 通常只是 `SetActive(false)`，并未销毁。只绑定 `destroyCancellationToken` 不能在对象回池时停止任务，应为每次启用周期创建独立的 `CancellationTokenSource`，在 `OnDisable` 或回池函数中取消并释放。

```csharp
private CancellationTokenSource disableCts;

private void OnEnable()
{
    disableCts?.Dispose();
    disableCts = new CancellationTokenSource();
    RunWhileEnabledAsync(disableCts.Token).Forget(Debug.LogException);
}

private void OnDisable()
{
    disableCts?.Cancel();
    disableCts?.Dispose();
    disableCts = null;
}
```

### 7.5 取消等待不一定终止底层操作

这是高频陷阱：

```csharp
ResourceRequest request = Resources.LoadAsync<GameObject>("Boss");
await request.WithCancellation(token);
```

Token 取消后，当前等待流程可以提前结束，不再执行后面的实例化逻辑；但 Unity 已经提交的底层资源加载未必支持真正中止，仍可能在引擎内部完成。

所以要区分：

```text
取消业务等待/后续逻辑
≠
保证底层 I/O、资源加载或第三方 SDK 操作被终止
```

是否能终止底层操作，取决于那个 API 是否原生支持取消或终止。

---

## 8. 取消、异常和 Forget 的处理

### 8.1 await 会传播异常

```csharp
private async UniTask LoadAsync(CancellationToken token)
{
    try
    {
        await RequestAsync(token);
    }
    catch (OperationCanceledException)
    {
        Debug.Log("流程取消");
    }
    catch (Exception exception)
    {
        Debug.LogException(exception);
    }
}
```

下层任务失败时，异常会在上层 `await` 位置重新抛出，因此可以由业务边界统一处理。

### 8.2 Forget 不能随便丢异常

```csharp
LoadAsync(token).Forget(Debug.LogException);
```

没有被正常观察的异常最终会进入 `UniTaskScheduler.UnobservedTaskException`；默认会记录日志。工程中可以配置全局处理，但顶层入口仍应明确异常策略。

### 8.3 取消通常表现为 OperationCanceledException

取消不是一般业务失败。可以单独捕获 `OperationCanceledException`，或者在高频场景使用 `SuppressCancellationThrow()` 返回取消标记，避免异常路径成本。

默认的 PlayerLoop 取消通常在循环检查点被发现，并非绝对即时。`cancelImmediately: true` 可以使用 Token 注册实现更及时的响应，但成本更高，不应无脑开启。

---

## 9. 超时

超时本质上也是取消策略：

```csharp
using CancellationTokenSource timeoutCts =
    new CancellationTokenSource();

timeoutCts.CancelAfterSlim(TimeSpan.FromSeconds(5));

await RequestAsync(timeoutCts.Token);
```

若同时存在“对象销毁”“用户点击取消”“请求超时”，可以使用 `CancellationTokenSource.CreateLinkedTokenSource` 合并 Token。

UniTask 官方更建议把超时 Token 传入任务内部，而不是只从外面调用 `.Timeout()`：外部超时可能只是停止等待并忽略结果，无法保证原任务停止。频繁创建超时源时可考虑复用 `TimeoutController`。

---

## 10. 串行、并发与并行

### 10.1 串行

```csharp
PlayerData data = await LoadPlayerDataAsync(token);
GameObject prefab = await LoadPlayerPrefabAsync(token);
```

第二个操作要等第一个完成后才开始。

### 10.2 并发等待

```csharp
UniTask<PlayerData> dataTask = LoadPlayerDataAsync(token);
UniTask<GameObject> prefabTask = LoadPlayerPrefabAsync(token);

var (data, prefab) = await UniTask.WhenAll(dataTask, prefabTask);
```

两个异步操作先后被提交，然后一起等待完成。总耗时通常接近较慢的那个，而不是两者耗时之和。

`WhenAll` 表示并发组合，不等于两个 C# 方法一定分别运行在不同线程。网络、资源和引擎操作如何执行，由各自底层实现决定。

常见组合：

- `UniTask.WhenAll`：全部完成后继续；
- `UniTask.WhenAny`：任意一个先完成后继续；
- `UniTask.WhenEach`：逐个处理完成结果。

### 10.3 UniTask 通常不能重复 await

UniTask 类似 `ValueTask`，同一个实例通常只能消费一次：

```csharp
UniTask task = UniTask.DelayFrame(10);

await task;
await task; // 错误用法
```

需要缓存并多次等待时，应根据场景使用 `.Preserve()`、`UniTask.Lazy` 或 `UniTaskCompletionSource`，不能直接照搬 `Task` 的复用习惯。

---

## 11. 主线程与线程池

普通 UniTask 帧等待不会自动开启后台线程：

```csharp
private async UniTask CalculateAsync()
{
    HeavyCalculate();       // 当前线程同步执行，可能卡主线程
    await UniTask.Yield();
}
```

纯 C# CPU 密集计算可以明确切换到线程池：

```csharp
private async UniTask<int> CalculateAsync()
{
    await UniTask.SwitchToThreadPool();

    int result = HeavyPureCSharpCalculation();

    await UniTask.SwitchToMainThread();

    resultText.text = result.ToString();
    return result;
}
```

后台线程中不要随意操作：

- `GameObject`、`Transform`、`Component`；
- 大部分 `UnityEngine` API；
- 只能在主线程访问的项目容器或第三方 SDK。

大量数据并行计算还应比较 C# Job System + Burst，而不是默认选择线程池。

---

## 12. 进度、Unity API 适配与回调包装

### 12.1 进度

```csharp
IProgress<float> progress =
    Progress.Create<float>(value => progressBar.value = value);

await request.ToUniTask(
    progress: progress,
    cancellationToken: token);
```

高频更新时要注意 Lambda 和 `System.Progress<T>` 的分配，可让组件直接实现 `IProgress<float>`，或者使用 UniTask 提供的轻量 `Progress`。

### 12.2 三种 Unity 异步操作写法

```csharp
await asyncOperation;
await asyncOperation.WithCancellation(token);
await asyncOperation.ToUniTask(progress, timing, token);
```

- 直接 `await`：最简单，按 Unity 原生异步操作完成时机恢复；
- `WithCancellation`：为等待增加取消；
- `ToUniTask`：需要进度、指定 `PlayerLoopTiming` 或更多参数时使用。

### 12.3 包装回调 API

旧 SDK 只有回调时，可以使用 `UniTaskCompletionSource<T>` 转换：

```csharp
private UniTask<string> LoginAsync()
{
    var source = new UniTaskCompletionSource<string>();

    sdk.Login(
        result => source.TrySetResult(result),
        error => source.TrySetException(new Exception(error)));

    return source.Task;
}
```

生产代码还要处理重复回调、取消注册、对象生命周期和 SDK 是否允许真正取消。

---

## 13. 一个完整的 Unity 加载入口例子

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public sealed class PlayerLoader : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;

    public void OnClickLoadPlayer()
    {
        LoadAndCreatePlayerAsync(destroyCancellationToken)
            .Forget(Debug.LogException);
    }

    private async UniTask LoadAndCreatePlayerAsync(
        CancellationToken token)
    {
        try
        {
            Debug.Log("开始加载");

            ResourceRequest request =
                Resources.LoadAsync<GameObject>("Player");

            await request.WithCancellation(token);

            token.ThrowIfCancellationRequested();

            GameObject prefab = request.asset as GameObject;
            if (prefab == null)
            {
                throw new InvalidOperationException(
                    "Resources/Player 加载失败");
            }

            Instantiate(
                prefab,
                spawnPoint.position,
                spawnPoint.rotation);

            Debug.Log("加载并创建完成");
        }
        catch (OperationCanceledException)
        {
            Debug.Log("对象销毁，取消后续创建流程");
        }
    }
}
```

这个例子包含的面试点：

1. 普通 Unity `void` 事件作为最外层入口；
2. 入口使用 `.Forget()`，外层不等待；
3. 内部业务方法返回 `UniTask`，可以组合和传播异常；
4. `Resources.LoadAsync` 真正启动 Unity 异步资源加载；
5. `await` 暂停当前方法，但不阻塞 Unity 主循环；
6. `destroyCancellationToken` 将流程绑定到对象生命周期；
7. 加载完成后回到主线程使用 `Instantiate`；
8. 取消后停止业务后续逻辑，但不承诺底层资源请求一定被终止；
9. 普通异常通过 `Forget(Debug.LogException)` 到入口处理，取消单独处理。

---

## 14. 常见工程陷阱

1. 认为方法加上 `async` 就会进入后台线程；
2. 第一个 `await` 前执行大量同步代码，仍然卡帧；
3. 到处 `.Forget()`，导致异常、结果和取消无法向上传递；
4. 不绑定生命周期，对象销毁后任务继续访问组件；
5. 对象池只绑定销毁 Token，回池后旧任务仍在运行；
6. 调用 `Cancel()`，但没有把 Token 传进真正等待的操作；
7. 把“取消等待”误认为“底层资源或网络请求必定终止”；
8. 在线程池访问 Unity 对象；
9. 把 `WhenAll` 说成必然多线程并行；
10. 对同一个 UniTask 实例重复 `await`；
11. 使用 `async void`，导致调用者无法等待和统一处理异常；
12. 混淆 `UniTask.Yield()` 与严格的下一帧，应该下一帧却发生同帧恢复；
13. 忘记释放 `CancellationTokenSource`、Addressables 句柄、网络请求等资源；
14. 只用 `.Timeout()` 忽略结果，却误以为原始操作已经停止；
15. 开启 UniTaskTracker 的完整堆栈跟踪后忘记关闭，造成额外调试开销。

---

## 15. 高频面试题与简答

### 1. UniTask 为什么比 Task 更适合 Unity？

> UniTask 针对 Unity PlayerLoop 和 Unity 异步对象做了集成，采用轻量的 `UniTask` 结构与自定义异步方法构建器，减少常规 Task 在按帧和高频异步场景中的分配，并提供取消、进度、PlayerLoop 时机和 Unity API 适配。

### 2. await 会开线程吗？

> 不会。await 先调用并观察一个可等待对象，未完成时保存状态并暂停当前方法，完成后恢复。是否使用后台线程取决于被等待操作的底层实现，或是否明确切换线程池。

### 3. Unity 异步资源加载是不是多线程？

> Unity 引擎底层可能使用后台加载线程完成数据读取和部分处理，但 Unity 对象集成以及后续大部分业务代码仍在主线程执行。多线程来自 Unity 的加载系统，不是 await 或 Forget 创建的。

### 4. Forget 有什么作用？

> 表示当前调用者启动任务后不等待它的最终结果。任务仍会执行和恢复。Forget 不创建线程，也不提供取消；它主要用于按钮、生命周期等最外层 `void` 入口，并应明确异常处理策略。

### 5. CancellationToken 与 Forget 有关系吗？

> 没有直接关系。Forget 决定调用者是否等待，Token 负责传递取消请求。无论任务是否被 Forget，都可以传 Token；无论是否传 Token，都可以被上层 await。

### 6. 取消 Token 能直接杀死任务吗？

> 不能。它是协作式取消，操作必须接收并检查 Token。取消等待也不保证底层操作能被终止，具体要看底层 API 是否支持真正取消。

### 7. UniTask 与协程如何选择？

> 简单延迟和逐帧流程可以使用协程；需要返回值、异常传播、取消、超时、并发加载和调用链组合时，UniTask 通常更清晰。两者都不会让同步耗时计算自动进入后台线程。

### 8. WhenAll 是多线程吗？

> 不一定。它先启动多个异步操作并等待全部完成，属于并发组合。底层操作是否在不同线程并行执行由各自实现决定。

### 9. 对象销毁后 UniTask 会自动停止吗？

> 不应假设自动停止。应传入 `destroyCancellationToken` 或 `GetCancellationTokenOnDestroy()`。如果对象只是禁用或回池，还需要单独的禁用周期 Token。

### 10. UniTask 能重复 await 吗？

> 同一个 UniTask 实例通常不能重复 await。需要多次等待时要使用 Preserve、Lazy、UniTaskCompletionSource，或者重新设计结果缓存方式。

### 11. UniTask.Yield 与 NextFrame 一样吗？

> 不完全一样。Yield 在指定 PlayerLoop 时机恢复，可能发生在当前帧；NextFrame 保证下一帧恢复。

### 12. 如何处理 Forget 任务的异常？

> 最好在业务边界内部捕获预期异常，或调用 `Forget(exception => ...)`；未观察异常最终会进入 `UniTaskScheduler.UnobservedTaskException`。取消应与普通失败区别处理。

### 13. UniTask 和 Unity Awaitable 怎么选？

> Awaitable 是新版 Unity 官方内置能力，适合减少第三方依赖；UniTask 的并发组合、PlayerLoop 时机、Tracker、异步流和第三方生态更完整。新项目按版本和需求评估，已有稳定 UniTask 项目通常无需盲目迁移。

---

## 16. 学习优先级与尚未深入的内容

### 面试必会

- async 方法执行到第一个未完成 await 才暂停；
- await、Forget、CancellationToken 三者区别；
- PlayerLoop 异步不等于多线程；
- Unity 异步资源加载的后台工作与主线程对象集成；
- `UniTask`、`UniTask<T>`、返回值和异常传播；
- 生命周期取消与 Token 逐层传递；
- 协程、Task、UniTask 的取舍；
- WhenAll 是并发组合，不保证多线程；
- 同一个 UniTask 通常不能等待两次。

### 项目中常用，建议接着学

- Addressables 加载、取消与句柄释放；
- UnityWebRequest 请求、错误、超时和取消；
- 场景加载进度与激活控制；
- 对象池中的启用/禁用生命周期 Token；
- `WhenAll`、`WhenAny` 和限流；
- `UniTaskCompletionSource<T>` 包装旧回调 API；
- UniTaskTracker 排查未结束任务。

### 进阶追问

- `PlayerLoopTiming` 的精确恢复阶段；
- `WithCancellation`、`ToUniTask` 与直接 await 的恢复时机差异；
- `SuppressCancellationThrow` 和立即取消的性能权衡；
- `UniTaskAsyncEnumerable`、异步事件流和背压；
- DOTween、Addressables、TextMeshPro 的 UniTask 适配；
- ECS 重设 PlayerLoop 后的 UniTask 注入问题；
- AOT、IL2CPP、线程池受限平台与 WebGL 的差异；
- UniTask、Unity Awaitable 和 ValueTask 的池化及重复 await 限制。

---

## 面试总结模板

> UniTask 是面向 Unity 的轻量 async/await 方案，通过自定义异步方法构建器和 PlayerLoop 集成来降低分配，并让资源加载、网络、场景及按帧等待能够用顺序代码组织。await 本身不会创建线程，它只在等待对象未完成时保存状态并暂停当前方法；资源加载是否使用后台线程取决于 Unity 引擎底层，Unity 对象集成和大部分业务代码仍在主线程。Forget 只表示最外层调用者不等待，不负责异步和取消；CancellationToken 则应从入口传到最深层并绑定对象生命周期。工程中还要处理异常、超时、对象池禁用、重复 await、底层操作能否真正取消以及资源句柄释放。

## 参考资料

- [Cysharp UniTask 官方仓库](https://github.com/Cysharp/UniTask)
- [Unity Awaitable 官方手册](https://docs.unity3d.com/cn/current/Manual/async-awaitable-introduction.html)
- [Unity AsyncOperation 官方文档](https://docs.unity3d.com/cn/current/ScriptReference/AsyncOperation.html)
