# Unity 协程面试总结

## 0. 一分钟快速复习

```text
调用协程方法
    ↓
得到IEnumerator状态机对象
    ↓
StartCoroutine交给Unity调度
    ↓
MoveNext执行到下一个yield return
    ↓
Current告诉Unity要等待什么
    ↓
条件满足后再次MoveNext
    ↓
MoveNext返回false或yield break，协程结束
```

最小示例：

```csharp
private Coroutine attackCoroutine;

private void Start()
{
    attackCoroutine =
        StartCoroutine(AttackCoroutine());
}

private IEnumerator AttackCoroutine()
{
    Debug.Log("开始");

    yield return new WaitForSeconds(1f);

    Debug.Log("一秒后继续");
}
```

需要同时区分：

```text
IEnumerator：编译器生成的状态机，保存执行进度
Coroutine：Unity返回的控制句柄，常用于StopCoroutine
yield return：暂停并把等待对象放到Current
StartCoroutine：真正把IEnumerator注册给Unity推进
```

协程通常运行在主线程。第一次yield之前、每次恢复后到下一个yield之间的代码都会在当前帧执行；其中出现重计算仍会造成卡顿。

常用等待：

```csharp
yield return null;                         // 下一帧
yield return new WaitForSeconds(1f);       // 缩放时间
yield return new WaitForSecondsRealtime(1f);// 真实时间
yield return new WaitForFixedUpdate();     // 下一物理阶段
yield return new WaitForEndOfFrame();      // 帧末附近
yield return new WaitUntil(() => ready);   // 等到条件为true
yield return new WaitWhile(() => loading); // 条件为true时继续等
yield return childCoroutine;               // 等子IEnumerator完成
yield break;                               // 立即结束
```

停止时保存同一个句柄：

```csharp
private void StopAttack()
{
    if (attackCoroutine == null)
        return;

    StopCoroutine(attackCoroutine);
    attackCoroutine = null;
}
```

不要重新调用 `AttackCoroutine()` 创建一个新IEnumerator，再拿新对象去停止旧协程。

生命周期规则：销毁MonoBehaviour或停用其GameObject会停止附着在它上面的协程；仅设置 `component.enabled = false` 不会自动停止协程。需要禁用组件时停止，应在OnDisable中显式StopCoroutine/StopAllCoroutines。

与UniTask的最短对照：

```text
协程 IEnumerator          UniTask
yield return              await
WaitForSeconds            UniTask.Delay
Coroutine句柄             UniTask/CancellationToken
结果常靠回调/共享变量     UniTask<T>直接返回结果
停止协程                  协作式取消Token
```

## 1. 什么是协程

Unity 协程是一种把方法拆分到多个时间点继续执行的机制。

协程方法返回 `IEnumerator`，通过 `yield return` 暂停执行。Unity 会保存当前执行位置和局部变量，并在满足条件后恢复协程。

```csharp
private IEnumerator AttackCoroutine()
{
    Debug.Log("开始攻击");

    yield return new WaitForSeconds(1f);

    Debug.Log("造成伤害");
}
```

启动协程：

```csharp
StartCoroutine(AttackCoroutine());
```

协程通常仍运行在 Unity 主线程中，它不是线程。把耗时计算放进协程并不会自动避免卡顿，只有执行到 `yield return` 时才会暂时让出执行权。

---

## 2. StartCoroutine API

`StartCoroutine` 是 `MonoBehaviour` 提供的启动协程方法。最常用的形式是：

```csharp
public Coroutine StartCoroutine(IEnumerator routine);
```

使用示例：

```csharp
private Coroutine attackCoroutine;

private void Start()
{
    attackCoroutine = StartCoroutine(AttackCoroutine());
}
```

其中：

```text
AttackCoroutine()               创建 IEnumerator 协程对象
StartCoroutine(...)             把协程交给 Unity 调度
attackCoroutine                 Unity 返回的协程控制句柄
```

`Coroutine` 只是用于标识和停止该协程的句柄，不是协程最终产生的业务结果。

调用协程方法本身只会创建状态机对象；`StartCoroutine` 开始推进它，并在当前调用中执行到第一次 `yield return` 才返回。因此，第一次 `yield` 之前如果有耗时逻辑，仍然会阻塞当前帧。若协程在没有产生任何 `yield` 的情况下直接执行完，`StartCoroutine` 可能返回 `null`。

### IEnumerator 的本质

`IEnumerator` 本身是一个 C# 接口。包含 `yield` 的协程方法经过编译后，C# 编译器会生成一个实现了 `IEnumerator` 的状态机对象。

```csharp
IEnumerator routine = AttackCoroutine();
```

这里的 `routine` 可以理解为“协程状态机对象”，它保存：

- 当前执行到的位置；
- 需要保留的局部变量；
- 当前 `yield return` 产生的等待对象；
- 下一次恢复执行的位置。

`IEnumerator` 最重要的成员可以简化理解为：

```csharp
public interface IEnumerator
{
    bool MoveNext();
    object Current { get; }
    void Reset();
}
```

Unity 调度协程主要使用 `MoveNext` 和 `Current`。编译器生成的迭代器通常不支持真正重置，调用 `Reset()` 往往会抛出 `NotSupportedException`；想重新执行协程，应重新调用协程方法获得新的 `IEnumerator`。

Unity 通过 `MoveNext()` 推进协程，通过 `Current` 读取本次 `yield return` 的等待对象：

```text
yield return null
→ Current 是 null
→ Unity 下一帧再次推进

yield return new WaitForSeconds(1f)
→ Current 是 WaitForSeconds 对象
→ Unity 等待后再次推进

协程执行完毕或 yield break
→ MoveNext() 返回 false
→ Unity 结束调度
```

需要区分 `IEnumerator` 和 `Coroutine`：

```csharp
IEnumerator routine = AttackCoroutine();
Coroutine handle = StartCoroutine(routine);
```

```text
IEnumerator routine   C# 生成的状态机对象，保存执行进度
Coroutine handle      Unity 返回的控制句柄，用于标识和停止协程
```

并不是所有 `IEnumerator` 都是 Unity 协程。只有把它交给 `StartCoroutine`，Unity 才会将它作为协程调度。

只调用协程方法不会启动 Unity 调度：

```csharp
IEnumerator routine = AttackCoroutine(); // 只获得 IEnumerator
StartCoroutine(routine);                 // 真正启动协程
```

### 常见重载

```csharp
StartCoroutine(AttackCoroutine());
StartCoroutine("AttackCoroutine");
StartCoroutine("AttackCoroutine", value);
```

推荐传入 `IEnumerator`。字符串形式不具备编译期类型检查，方法改名后不容易发现问题，而且只能方便地传递一个参数。

### 协程是否必须使用回调？

不需要。协程没有结果要交给外部时，直接启动即可：

```csharp
StartCoroutine(AttackCoroutine());
```

需要把异步加载结果交给调用者时，可以传入回调：

```csharp
private IEnumerator LoadAsync<T>(Action<T> callback)
    where T : UnityEngine.Object
{
    T loadedAsset = default;

    // 等待并获得资源……

    callback?.Invoke(loadedAsset);
}
```

调用者在调用位置定义回调：

```csharp
StartCoroutine(LoadAsync<Sprite>(sprite =>
{
    image.sprite = sprite;
}));
```

这里的关系是：

```text
sprite => image.sprite = sprite   实际传入的匿名回调函数
callback                          保存该函数的 Action<T> 参数
loadedAsset                       加载出来的资源变量
callback.Invoke(loadedAsset)      调用回调，并传入资源
```

`Action<T>` 的返回类型是 `void`。这里不是协程返回 `loadedAsset`，而是把 `loadedAsset` 作为参数传给回调。回调只在外部需要获取结果时使用。

---

## 3. 常见 yield 用法

```csharp
yield return null;
```

暂停协程，下一帧继续。

```csharp
yield return new WaitForSeconds(2f);
```

使用缩放时间等待，受 `Time.timeScale` 影响。它不是精确定时器：等待从当前帧末开始计算，时间满足后也要到第一个可恢复的帧才继续，因此实际墙钟时间可能略长于填写值。

```csharp
yield return new WaitForSecondsRealtime(2f);
```

等待真实时间两秒，不受 `Time.timeScale` 影响。

```csharp
yield return new WaitForFixedUpdate();
```

等待下一次物理更新阶段。

```csharp
yield return new WaitForEndOfFrame();
```

等待当前帧接近结束。

```csharp
yield return new WaitUntil(() => isReady);
yield return new WaitWhile(() => isLoading);
```

分别表示等待条件变为 `true`，以及条件保持 `true` 时持续等待。

```csharp
yield break;
```

立即结束整个协程，后续代码不再执行。

---

## 4. 等待其他任务

等待另一个协程完成：

```csharp
private IEnumerator BattleCoroutine()
{
    yield return StartCoroutine(PlayAnimationCoroutine());

    Debug.Log("动画结束，继续战斗");
}
```

等待场景异步加载：

```csharp
private IEnumerator LoadSceneCoroutine()
{
    AsyncOperation operation =
        SceneManager.LoadSceneAsync("GameScene");

    yield return operation;

    Debug.Log("场景加载完成");
}
```

---

## 5. 停止协程

推荐保存协程引用：

```csharp
private Coroutine runningCoroutine;

private void Begin()
{
    runningCoroutine = StartCoroutine(AttackCoroutine());
}

private void Cancel()
{
    if (runningCoroutine == null)
        return;

    StopCoroutine(runningCoroutine);
    runningCoroutine = null;
}
```

停止当前组件启动的所有协程：

```csharp
StopAllCoroutines();
```

注意：

- `gameObject.SetActive(false)` 会停止该对象上的协程；
- 销毁 GameObject 或相关组件会停止协程；
- 仅执行 `enabled = false`，已经启动的协程通常仍会继续；
- GameObject 再次启用后，之前停止的协程不会自动恢复；
- 强制停止协程时，协程中尚未执行的状态清理代码也不会执行。

需要在禁用时停止并重置状态，可以这样写：

```csharp
private void OnDisable()
{
    StopAllCoroutines();
    isAttacking = false;
}
```

---

## 6. 常见使用场景

- 技能冷却和延迟；
- 动画、对话和剧情流程；
- 定时生成敌人；
- 等待某个条件成立；
- 异步资源或场景加载；
- 把大量工作分散到多帧处理。

分帧处理示例：

```csharp
private IEnumerator CreateEnemiesCoroutine()
{
    for (int i = 0; i < 1000; i++)
    {
        CreateEnemy();

        if (i % 20 == 0)
        {
            yield return null;
        }
    }
}
```

分帧处理只是把计算分散到多帧，并不会减少总计算量。

---

## 7. 常见问题

### 协程和线程有什么区别？

协程通常在主线程分段执行，适合等待和流程控制；线程可以在后台并行计算，但不能随意调用大部分 Unity API。

### 协程和 Update 计时有什么区别？

`Update` 适合连续状态和输入处理；协程适合有明确先后顺序的延迟流程。两者都可以实现计时，应根据代码可读性和控制需求选择。

### yield return null 和 yield break 有什么区别？

- `yield return null`：暂停到下一帧，然后继续；
- `yield break`：直接结束协程，不再继续。

### 为什么不能用协程处理大量计算？

因为协程通常仍运行在主线程。如果在一次 `yield` 之前执行大量计算，当前帧仍然会卡顿。可以主动分帧，或者把不使用 Unity API 的纯计算交给后台线程或 Job System。

### 禁用脚本会停止协程吗？

仅设置 `MonoBehaviour.enabled = false` 通常不会停止已启动的协程；禁用 GameObject 或销毁对象会停止相关协程。

### 协程可能重复启动吗？

可以。每次调用 `StartCoroutine` 都可能创建一个新的协程实例，应使用状态变量或保存 `Coroutine` 引用避免重复启动。

---

## 8. 面试回答模板

> Unity 协程是一种分段执行方法的机制。协程返回 `IEnumerator`，通过 `yield return` 暂停，Unity 在指定时间或条件满足后恢复执行。协程通常仍在主线程运行，因此它不是多线程，也不能自动解决耗时计算造成的卡顿。它适合延迟、冷却、动画流程、条件等待和分帧处理。常见写法有 `yield return null`、`WaitForSeconds`、`WaitUntil` 和 `yield break`。禁用 GameObject 或销毁对象会停止相关协程，但只禁用 `MonoBehaviour` 通常不会停止已经运行的协程。

一句话记忆：

> 协程是主线程上的分段执行，`yield return` 表示暂停并等待，`yield break` 表示彻底结束。

## 参考资料

- [MonoBehaviour.StartCoroutine](https://docs.unity3d.com/kr/current/ScriptReference/MonoBehaviour.StartCoroutine.html)
- [WaitForSeconds](https://docs.unity3d.com/ja/2023.2/ScriptReference/WaitForSeconds.html)
