# Unity C# 空值与异常处理

## 1. null是什么

`null`表示引用变量当前没有指向普通C#对象：

```csharp
PlayerData player = null;
```

直接访问成员会抛 `NullReferenceException`：

```csharp
player.Health = 100;
```

普通值类型默认不能为null：

```csharp
// int score = null; // 编译错误
```

需要可空值类型时使用 `Nullable<T>` 或 `T?`：

```csharp
int? score = null;

if (score.HasValue)
{
    Debug.Log(score.Value);
}
```

## 2. 常用null运算符

### `?.`：有对象才访问

```csharp
player?.TakeDamage(10);
```

普通C#对象中大致等价于：

```csharp
if (player != null)
{
    player.TakeDamage(10);
}
```

若返回成员是值类型，结果通常会提升为可空值：

```csharp
int? health = player?.Health;
```

### `??`：为null时使用备用值

```csharp
string displayName = playerName ?? "Unknown";
```

### `??=`：为null时才赋值

```csharp
cachedList ??= new List<int>();
```

大致相当于：

```csharp
if (cachedList == null)
{
    cachedList = new List<int>();
}
```

### `!`：只压制编译器警告

启用可空引用分析时：

```csharp
player!.TakeDamage(10);
```

`!`不会进行运行时null检查，也不会创建对象；player实际为null时仍会抛异常。Unity 2022项目是否启用可空引用分析取决于编译配置。

## 3. UnityEngine.Object的“假null”

`GameObject`、`Component`、`MonoBehaviour`、`ScriptableObject`等继承 `UnityEngine.Object`。这些对象通常同时包含：

```text
C#托管包装对象
    ↕
Unity C++原生对象
```

调用 `Destroy` 后，原生对象被销毁，但C#包装对象可能仍等待GC。Unity重载了 `==`、`!=` 和bool判断，使这种已经失去原生对象的包装器表现得像null：

```csharp
GameObject target = new GameObject("Target");
Destroy(target);

// 在原生对象真正完成销毁后：
if (target == null)
{
    Debug.Log("目标已销毁");
}
```

但它不一定是真正的CLR null：

```csharp
bool realNull = ReferenceEquals(target, null);
```

对于已销毁对象，Unity的 `target == null` 可能为true，而 `ReferenceEquals(target, null)` 仍为false。

### Unity对象不要依赖 `?.` 和 `??` 判断已销毁状态

C#的 `?.`、`??` 不能被Unity重载，它们检查的是实际托管引用，不会使用Unity的假null规则。已销毁Unity对象的托管包装器仍存在时：

```csharp
target?.SetActive(false);
```

可能仍尝试访问已销毁对象并产生 `MissingReferenceException`。对可能已销毁的Unity对象，优先使用Unity重载的判断：

```csharp
if (target == null)
    return;

target.SetActive(false);
```

同理，`is null`、`ReferenceEquals`检查真实CLR引用，不适合代替 `== null` 判断Unity对象是否已经失去原生对象。

## 4. 异常是什么

异常表示当前操作无法按正常流程继续，并会沿调用栈寻找可处理它的 `catch`：

```csharp
throw new InvalidOperationException("当前状态不允许攻击");
```

常见异常：

- `NullReferenceException`：访问null引用成员；
- `MissingReferenceException`：访问已销毁Unity对象；
- `ArgumentException` / `ArgumentNullException`：调用参数非法；
- `KeyNotFoundException`：Dictionary索引器找不到Key；
- `InvalidOperationException`：对象状态不允许该操作；
- `IndexOutOfRangeException` / `ArgumentOutOfRangeException`：索引越界。

## 5. try、catch和finally

```csharp
try
{
    LoadSaveFile();
}
catch (IOException exception)
{
    Debug.LogError($"读取存档失败：{exception.Message}");
}
finally
{
    Debug.Log("无论成功还是失败都会执行");
}
```

- `try`：放可能失败的操作；
- `catch`：处理自己真正能够恢复或转换的异常；
- `finally`：无论正常结束、return还是异常，通常都会执行，适合释放必须清理的资源。

优先捕获具体异常，不要随意用空的 `catch (Exception)` 吞掉所有错误：

```csharp
catch (Exception)
{
    // 什么也不做：错误被隐藏，调试困难。
}
```

如果记录后仍要向上传播，使用：

```csharp
catch (Exception exception)
{
    Debug.LogException(exception);
    throw;
}
```

`throw;`保留原始堆栈；`throw exception;`会改变重新抛出位置显示的堆栈，不应随意替代。

## 6. Try模式与异常的选择

可预期、经常发生的失败优先使用Try模式：

```csharp
if (items.TryGetValue(itemId, out ItemData item))
{
    Use(item);
}
```

不要使用异常控制普通分支：

```csharp
try
{
    ItemData item = items[itemId];
}
catch (KeyNotFoundException)
{
    // 不建议把“没有这个ID”作为频繁正常流程。
}
```

异常对象和堆栈展开都有成本，真正抛异常通常远比普通if/Try判断昂贵。`try`块本身不是主要问题，重点是不在Update和大循环中把异常当正常逻辑频繁抛出。

适合异常的情况：

- 调用方违反API约定；
- 数据或状态损坏，当前操作不能可靠继续；
- 文件、网络、反序列化等外部操作出现无法由当前层正常表示的失败；
- 当前层可以增加上下文后继续向上传播。

适合返回bool/Try模式的情况：

- 查找可能不存在；
- 射线可能没有命中；
- 用户输入可能无效；
- 这是业务正常分支而不是程序故障。

## 7. Unity生命周期方法中抛出异常会怎样

`Awake`、`Start`、`Update`、按钮回调等方法是由Unity调用的。未捕获异常到达Unity调用边界后，Unity通常会把异常和堆栈记录到Console，并终止这一次方法调用：

```csharp
private void Update()
{
    MovePlayer();
    throw new InvalidOperationException("测试异常");
    // 这一帧中这里后面的代码不会执行。
}
```

不要把它理解成“Unity会自动恢复业务状态”：

- 游戏进程通常仍会继续运行，而不是像普通命令行程序一样立即退出；
- Unity通常不会因此自动禁用该组件；下一帧仍可能再次调用Update并再次报错；
- 当前调用中，异常位置之后的代码不会执行；
- 已经执行过的赋值、扣血、创建对象等副作用不会自动撤销；
- Development Build和正式Player的日志位置、堆栈配置可能不同，因此仍要实机验证。

所以真正需要保持一致性的流程，不能依靠Unity替你“回滚”。应在合适的业务边界捕获、清理并决定重试、降级还是终止该流程。

## 8. 协程中的异常

协程是Unity多次调用IEnumerator状态机推进的。异常发生时，当前协程通常会被终止并记录错误，后续yield和代码不再继续。

下面的外层try只能捕获“创建并首次启动协程时同步发生”的异常，不能可靠捕获协程在后续帧恢复时抛出的异常，因为调用者早已返回：

```csharp
try
{
    StartCoroutine(LoadCoroutine());
}
catch (Exception exception)
{
    // 捕获不到LoadCoroutine在后续帧恢复时抛出的异常。
    Debug.LogException(exception);
}
```

而且C#迭代器不允许在带有 `catch` 的try代码块中使用 `yield return`。协程中常见做法是：

- 在每个可能失败的同步代码段附近单独try/catch；
- 对UnityWebRequest等API检查结果并使用 `yield break` 正常结束；
- 复杂的返回值、组合、取消和异常传播流程改用Task/UniTask。

```csharp
private IEnumerator DownloadConfig(string url)
{
    using UnityWebRequest request = UnityWebRequest.Get(url);
    yield return request.SendWebRequest();

    if (request.result != UnityWebRequest.Result.Success)
    {
        Debug.LogError(
            $"配置下载失败：{request.responseCode}，{request.error}",
            this);
        yield break;
    }

    try
    {
        ApplyConfig(request.downloadHandler.text);
    }
    catch (Exception exception)
    {
        Debug.LogException(exception, this);
        ApplyDefaultConfig();
    }
}
```

## 9. Task和UniTask中的异常

返回 `Task`、`Task<T>`、`UniTask` 或 `UniTask<T>` 的异步方法会把未处理异常保存到任务中；上层 `await` 该任务时，异常会在await位置继续抛出：

```csharp
private async UniTask InitializeAsync(CancellationToken token)
{
    try
    {
        ConfigData config = await LoadConfigAsync(token);
        ApplyConfig(config);
    }
    catch (OperationCanceledException)
    {
        // 生命周期结束或用户主动取消，不一定是程序错误。
    }
    catch (Exception exception)
    {
        Debug.LogException(exception, this);
        ApplyDefaultConfig();
    }
}
```

Unity按钮和生命周期回调必须是void时，让它只作为最外层入口：

```csharp
private void Start()
{
    InitializeAsync(destroyCancellationToken)
        .Forget(exception => Debug.LogException(exception, this));
}
```

注意：

- 业务调用链内部尽量继续 `await`，让异常向上传到统一边界；
- 不要到处Forget，否则调用者不能等待、接收结果或统一处理异常；
- 尽量避免 `async void`，调用者不能await它，也无法通过返回任务捕获异常；
- `OperationCanceledException`表示取消路径，应和下载失败、解析失败等真正错误分开处理。

## 10. Unity API失败不一定抛异常

Unity开发中很多“没成功”是正常结果，不应全部使用try/catch：

```csharp
if (!Physics.Raycast(ray, out RaycastHit hit))
{
    // 没命中是正常分支。
}

if (!TryGetComponent(out Rigidbody body))
{
    // 没有组件是可检查结果。
}

if (!items.TryGetValue(id, out ItemData item))
{
    // 没找到Key是正常分支。
}
```

常见Unity异步API也经常通过状态、错误字段或null报告失败：

- `UnityWebRequest`完成后检查 `result`、`responseCode` 和 `error`；
- AssetBundle或资源加载后检查Bundle、Request及asset是否为null；
- 射线、Overlap、TryGetComponent和TryGetValue使用bool/null分支。

这类结果只有在“当前业务约定要求它必须成功，失败后该层无法继续”时，才考虑转换成异常交给更上层处理。

## 11. 日志、上报和异常恢复不是一回事

`Debug.LogError("失败")`只是输出一条错误日志，下一行代码仍会继续；`throw new Exception(...)`才会中断当前正常流程并沿调用栈寻找catch。`Debug.LogException(exception)`则是把一个已有异常及其堆栈记录出来，本身不是重新抛出异常。

捕获异常后，推荐使用 `Debug.LogException(exception, context)` 保留异常类型和堆栈，并关联发生问题的Unity对象：

```csharp
catch (Exception exception)
{
    Debug.LogException(exception, this);
}
```

`Application.logMessageReceived`可以接收主线程日志；`Application.logMessageReceivedThreaded`还能接收其他线程日志，但回调可能并发发生，代码必须线程安全，并且不能随意调用只能在主线程使用的Unity API。

```csharp
private void OnEnable()
{
    Application.logMessageReceived += OnLogReceived;
}

private void OnDisable()
{
    Application.logMessageReceived -= OnLogReceived;
}

private void OnLogReceived(
    string message,
    string stackTrace,
    LogType type)
{
    if (type == LogType.Exception)
    {
        // 收集版本、场景和错误信息，交给项目的上报模块。
    }
}
```

这个事件只能帮助收集已经产生的日志，不等于catch，不会让失败的代码重新执行，也不会恢复损坏的游戏状态。正式项目的异常上报通常还要附带：游戏版本、平台、设备、当前场景、玩家流程节点和堆栈；不要记录密码、Token等敏感数据。

## 12. Unity开发建议

- Inspector必填引用可以在 `Awake`/`OnValidate` 尽早验证并给出清晰错误；
- 不要为了避免NullReference到处使用 `?.`，这可能隐藏初始化和生命周期错误；
- 对UnityEngine.Object使用 `== null` 检查未赋值或已销毁状态；
- 对普通C#对象可使用 `?.`、`??`、`is null` 等标准写法；
- 存档、网络和AB下载失败需要记录上下文并提供重试、默认值或回退，而不是只catch后沉默；
- 异步Task/UniTask中的异常会在await处传播，下一专题继续讲取消与异常观察。

可以把异常管理记成五步：

```text
预防：提前校验Inspector引用、参数和状态
识别：区分正常失败结果与真正异常
处理：只在能够恢复或增加上下文的边界catch
恢复：重试、默认值、回退界面、停止当前流程
记录：保留异常类型、上下文和完整堆栈
```

## 13. 面试简答

> Unity异常管理不是到处加try/catch，而是区分正常失败和程序异常。射线未命中、TryGetValue失败、UnityWebRequest失败等通常检查返回值或状态；真正无法继续的错误才抛异常。生命周期回调中的未捕获异常通常会由Unity记录并终止本次调用，但不会自动回滚状态；协程异常会使该协程终止，外层StartCoroutine通常捕获不到后续帧异常；Task/UniTask异常则沿await传播，最外层Forget需要记录异常。捕获时优先具体异常，能恢复就重试或降级，不能恢复就记录上下文并继续向上抛出。

## 参考

- [Unity 2022.3：Unity中的.NET概述](https://docs.unity3d.com/cn/2022.3/Manual/overview-of-dot-net-in-unity.html)
- [Unity 2022.3：MonoBehaviour](https://docs.unity3d.com/kr/2022.3/ScriptReference/MonoBehaviour.html)
- [Unity 2022.3：Debug.LogException](https://docs.unity3d.com/cn/2022.3/ScriptReference/Debug.LogException.html)
- [Unity 2022.3：Application](https://docs.unity3d.com/cn/2022.3/ScriptReference/Application.html)
- [Unity 2022.3：UnityWebRequest](https://docs.unity3d.com/cn/2022.3/ScriptReference/Networking.UnityWebRequest.html)
- [Microsoft：C# null运算符](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/null-safety/null-operators)
- [Microsoft：异常处理语句](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/exception-handling-statements)
