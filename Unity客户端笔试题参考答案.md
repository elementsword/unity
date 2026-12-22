# Unity 客户端笔试题参考答案

> 说明：这是一份“参考答题思路”，不是唯一实现。第 1 题的题面确实存在语义和需求设计问题，答案中会明确指出，而不是只顺着预设结论回答。

## 第 1 题：委托与事件

### 1. 为什么血条不刷新？为什么换场景后表现可能不同？

`OnHpChanged` 声明的是一个公开的委托字段，不是事件：

```csharp
public Action<int> OnHpChanged;
```

A 使用 `+=`，是在现有调用列表后追加监听：

```csharp
player.OnHpChanged += RefreshHpBar;
```

B 使用 `=`，会把整个委托调用列表替换为 `PlayHitEffect`：

```csharp
player.OnHpChanged = PlayHitEffect;
```

如果 A 先执行、B 后执行，B 会覆盖 A 的监听，因此受击特效正常而血条不刷新。如果 B 先执行、A 后执行，调用列表中会同时存在两个方法，两者都能收到通知。

不同 `MonoBehaviour` 之间的 `Start` 相对执行顺序不能仅凭代码书写顺序推断。场景中的激活状态、实例化时机、脚本执行顺序设置，以及 `Player` 是否跨场景常驻，都会让问题表现不同。如果题面坚持“B 一定比 A 晚初始化”，那么结果应当稳定复现，而不是“有的场景正常”；这也是题面不严谨之处。

### 2. 只改 Player 中的一行，如何让 B 在编译期报错？

```csharp
public event Action<int> OnHpChanged;
```

改成 `event` 后，类外部只能使用 `+=` 和 `-=` 订阅或退订，不能：

- 用 `=` 替换或清空整个调用列表；
- 读取委托值或获取调用列表；
- 直接调用 `OnHpChanged(...)`。

事件只能由声明它的 `Player` 在类内部触发。实际项目中还可以把命名改成 `HpChanged`；`OnHpChanged` 通常更适合作为类内部触发事件的方法名。

订阅者还应在生命周期结束时退订，例如：

```csharp
private void OnEnable()
{
    player.OnHpChanged += RefreshHpBar;
}

private void OnDisable()
{
    player.OnHpChanged -= RefreshHpBar;
}
```

### 3. 监听者需要返回 bool，Action 还够用吗？

`Action<int>` 没有返回值，形式上应改为 `Func<int, bool>` 或自定义委托。但直接把血量变化事件改成 `Func<int, bool>` 并不合理：

1. “是否免疫本次伤害”应在扣血之前查询，而 `OnHpChanged` 表示扣血后的通知；
2. 多播委托直接调用时只能拿到最后一个监听者的返回值，前面监听者的返回值会丢失；
3. 题目没有定义多个监听者之间采用“任意一个同意即可”“全部同意”还是优先级规则，因此需求不完整。

更合理的做法是把“伤害决策”和“血量变化通知”拆开。以下示例采用“任意监听者返回 true，则免疫”的规则：

```csharp
public class Player
{
    public event Action<int> HpChanged;
    public event Func<int, bool> ImmunityRequested;

    private int _hp = 100;

    public void TakeDamage(int damage)
    {
        if (ShouldIgnoreDamage(damage))
            return;

        _hp -= damage;
        HpChanged?.Invoke(_hp);
    }

    private bool ShouldIgnoreDamage(int damage)
    {
        var listeners = ImmunityRequested;
        if (listeners == null)
            return false;

        foreach (Func<int, bool> listener in listeners.GetInvocationList())
        {
            if (listener(damage))
                return true;
        }

        return false;
    }
}
```

如果免疫规则会继续变复杂，更适合使用伤害上下文和规则接口，而不是让事件承担有顺序、有决策权的业务流程。

### 对第 1 题题面的评价

这题可以考出 `delegate` 字段与 `event` 的区别，但第 3 问把“状态变化通知”和“伤害决策”混在了一起；多监听者返回值的聚合规则也没有定义。严格回答时应先指出这些问题，再说明在某个明确假设下如何实现。

---

## 第 2 题：背包列表刷新

### 1. 原代码的问题

每次 `Refresh` 都重新实例化全部列表项，却没有清理或复用旧项。连续拾取三次后，界面上会累计出现多批重复内容，层级中的对象数量也会持续增长，带来实例化、布局重建、GC 和内存开销。

### 2. 基础修复

可以缓存已经创建的视图，数量不够时再创建，多余的先隐藏：

```csharp
public class BagPanel : MonoBehaviour
{
    [SerializeField] private Transform _content;
    [SerializeField] private BagItemView _itemPrefab;

    private readonly List<BagItemView> _views = new List<BagItemView>();

    public void Refresh(IReadOnlyList<ItemData> items)
    {
        while (_views.Count < items.Count)
        {
            var view = Instantiate(_itemPrefab, _content);
            _views.Add(view);
        }

        for (int i = 0; i < items.Count; i++)
        {
            _views[i].gameObject.SetActive(true);
            _views[i].Bind(items[i]);
        }

        for (int i = items.Count; i < _views.Count; i++)
            _views[i].gameObject.SetActive(false);
    }
}
```

如果列表可能明显缩小，还可以给缓存设置上限，销毁长期不用的超额对象。

### 3. 每 0.1 秒刷新、列表 200 项时怎么办？

上面的对象复用避免了反复实例化，但每秒对 200 项完整 `Bind` 十次，仍可能造成纹理设置、文本更新、布局重建等开销。更合适的方案是：

- 按道具唯一 ID 做差量更新，只刷新变化项；
- 对滚动列表做虚拟化，只创建并绑定可视区域附近的视图；
- 合并同一帧内的多次数据变更，降低刷新频率；
- 避免每项触发一次完整布局重建，在批量修改后统一重建。

---

## 第 3 题：UGUI 点击穿透

场景点击逻辑开始前，应先判断当前按下位置是否命中 UI：

```csharp
using UnityEngine.EventSystems;

private static bool IsPointerOverUI()
{
    if (EventSystem.current == null)
        return false;

    for (int i = 0; i < Input.touchCount; i++)
    {
        Touch touch = Input.GetTouch(i);
        if (EventSystem.current.IsPointerOverGameObject(touch.fingerId))
            return true;
    }

    return EventSystem.current.IsPointerOverGameObject();
}

private void Update()
{
    if (!Input.GetMouseButtonDown(0))
        return;

    if (IsPointerOverUI())
        return;

    HandleSceneClick();
}
```

移动端必须传入 `fingerId`。判断最好发生在按下的那一帧；如果等手指抬起后再判断，部分输入模块已经不再认为指针位于 UI 上。使用新输入系统时，应从对应的指针事件或 UI Input Module 取得正确的 pointer ID。

可能失效或结果不符合预期的情况包括：

- 没有 `EventSystem`、输入模块或 Canvas 上没有 `GraphicRaycaster`；
- UI 图形的 `Raycast Target` 被关闭；
- 父级 `CanvasGroup.blocksRaycasts` 或 `interactable` 被关闭；
- 顶层透明图形仍开启了 `Raycast Target`，意外挡住下方按钮；
- World Space Canvas 没有配置正确的事件相机；
- 多点触控时只判断了鼠标或错误的手指 ID；
- 项目同时混用多套输入或射线系统，却只查询了其中一套。

一个 UGUI 组件要正常响应点击，通常需要：对象处于激活状态、可射线命中的 `Graphic`、Canvas 的 `GraphicRaycaster`、场景中的 `EventSystem` 和匹配的输入模块；若使用 `Button`，它本身和父级 `CanvasGroup` 还必须允许交互，并且不能被其他可射线图形遮挡。

---

## 第 4 题：权重随机

```csharp
public static class ShapeContext
{
    public enum EShape
    {
        Circle,
        Square,
        Triangle,
    }

    private static readonly int[] Weights = { 50, 30, 20 };

    public static EShape GetRandomShape()
    {
        int total = 0;
        for (int i = 0; i < Weights.Length; i++)
        {
            if (Weights[i] < 0)
                throw new ArgumentOutOfRangeException(nameof(Weights));

            total += Weights[i];
        }

        if (total <= 0)
            throw new InvalidOperationException("At least one weight must be positive.");

        int roll = UnityEngine.Random.Range(0, total);

        for (int i = 0; i < Weights.Length; i++)
        {
            if (roll < Weights[i])
                return (EShape)i;

            roll -= Weights[i];
        }

        throw new InvalidOperationException("Invalid weight configuration.");
    }
}
```

整数版 `Random.Range(0, total)` 的上界不包含在结果内，因此上述区间划分正确。

如果权重需要动态配置，不应再假设枚举值与数组下标永远一一对应。更稳妥的是配置一组 `(形状, 权重)` 条目，并校验：权重不能为负、零权重永不抽中、总权重必须大于零、形状不能重复。新增第四种形状后，只需新增配置条目。若仍采用数组，必须同时校验数组长度和枚举数量。

要求连续两次不能相同时，可以在本次抽取时把上一次结果排除，再对其余权重重新求和，而不是无限重抽。若除上次结果外没有任何正权重项，则需求本身无法满足，应返回失败或允许重复。

---

## 第 5 题：引导管理器

原代码至少有这些隐患：

1. `Instance = this` 会被后创建的实例直接覆盖，没有重复实例保护；
2. 订阅了全局静态事件但没有退订，可能造成重复回调、对象无法释放或已销毁对象仍被调用；
3. 如果管理器跨场景常驻，需要处理 `DontDestroyOnLoad` 和场景 UI 引用失效；如果不常驻，则必须在销毁时清空静态实例；
4. 每次升级都直接 `AddComponent<GuideFinger>()`，同一个按钮可能被重复添加组件；
5. 目标按钮可能已经销毁、尚未创建或不属于当前场景。

一种修复方式如下：

```csharp
public sealed class GuideManager : MonoBehaviour
{
    public static GuideManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        EventCenter.OnLevelUp += ShowLevelUpGuide;
    }

    private void OnDisable()
    {
        EventCenter.OnLevelUp -= ShowLevelUpGuide;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void ShowLevelUpGuide(Button targetButton)
    {
        if (targetButton == null)
            return;

        var finger = targetButton.GetComponent<GuideFinger>();
        if (finger == null)
            finger = targetButton.gameObject.AddComponent<GuideFinger>();

        finger.Show();
    }
}
```

如果该管理器本来就应该随场景销毁，则不要调用 `DontDestroyOnLoad`；核心是明确所有权和生命周期，而不是所有管理器都强行做成永久单例。

---

## 第 6 题：值类型与引用类型传参

`LevelResult` 是结构体，传入 `Settle` 时复制了一份值。`Star` 和 `Rank` 的修改只发生在副本上，因此调用后仍为：

```text
Star = 1
Rank = "C"
```

但结构体中的 `Bag` 字段保存的是 `RewardBag` 引用。结构体复制时只复制了该引用，原结构体和副本仍指向同一个 `RewardBag` 对象，因此：

```text
Bag.Coin = 150
```

最终结果是 `1、"C"、150`。

如果把 `LevelResult` 改成 `class`，`Settle` 收到的是同一个对象的引用，结果变为：

```text
Star = 3
Rank = "C+"
Bag.Coin = 150
```

如果保留结构体但希望修改回传，可以使用 `ref LevelResult result`，不过业务数据对象通常使用类更直观。

---

## 第 7 题：异步回调时序

原代码在发起异步加载后，立刻把旧的 `_icon` 赋给 Image。回调执行时只修改了 `_icon` 字段，却没有再次更新 `_iconImage`，所以 UI 可能显示旧图或空图。

同时还存在请求乱序问题：玩家快速切换英雄时，较早请求可能最后完成，从而覆盖当前英雄。可以使用请求版本号丢弃过期回调：

```csharp
public class HeroPanel : MonoBehaviour
{
    [SerializeField] private Image _iconImage;

    private int _requestVersion;

    public void ShowHero(int heroId)
    {
        int version = ++_requestVersion;
        _iconImage.sprite = null;

        LoadIconAsync(heroId, sprite =>
        {
            if (this == null || version != _requestVersion)
                return;

            _iconImage.sprite = sprite;
            if (sprite != null)
                _iconImage.SetNativeSize();
        });
    }

    private void OnDisable()
    {
        // 使所有尚未完成的旧回调失效。
        _requestVersion++;
    }

    private void LoadIconAsync(int heroId, Action<Sprite> onComplete)
    {
        var request = Resources.LoadAsync<Sprite>($"Icon/Hero_{heroId}");
        request.completed += _ =>
        {
            onComplete?.Invoke(request.asset as Sprite);
        };
    }
}
```

即使修复了“回调内更新 UI”，仍要处理：面板关闭或销毁后的回调、快速点击造成的乱序、资源不存在、重复请求同一资源，以及使用 Addressables 时句柄的取消与释放。大型项目通常会把这些逻辑放到可取消的资源服务中，并增加缓存。

---

## 第 8 题：扇形范围判定

```csharp
public static bool IsInSector(
    Vector3 point,
    Vector3 center,
    Vector3 forward,
    float radius,
    float angle)
{
    if (radius < 0f || angle < 0f)
        return false;

    Vector3 toPoint = point - center;
    toPoint.y = 0f;
    forward.y = 0f;

    float distanceSqr = toPoint.sqrMagnitude;
    if (distanceSqr > radius * radius)
        return false;

    // 目标就在扇形顶点，认为命中。
    if (distanceSqr <= Mathf.Epsilon)
        return true;

    if (forward.sqrMagnitude <= Mathf.Epsilon)
        return false;

    if (angle >= 360f)
        return true;

    float cosHalfAngle = Mathf.Cos(angle * 0.5f * Mathf.Deg2Rad);
    float dot = Vector3.Dot(toPoint.normalized, forward.normalized);
    return dot >= cosHalfAngle - 0.00001f;
}
```

性能方面使用平方距离避免了距离开方，并使用点积和余弦阈值避免 `Vector3.Angle` 内部的反余弦计算。需要明确处理负半径、零方向、目标位于圆心、0 度或超过 360 度，以及浮点边界误差。若每帧检测大量目标，还可以提前缓存归一化后的水平朝向和夹角余弦。

---

## 第 9 题：日志容量

严格来说，在当前单线程代码和“每次只添加一条”的前提下：

```csharp
_logs.Remove(_logs[0]);
```

通常确实会删除索引 0 的元素，因为 `_logs[0]` 本身就是列表中的第一个匹配值。即使有重复字符串，第一次匹配仍然是索引 0。因此把它改成：

```csharp
_logs.RemoveAt(0);
```

主要是语义更直接，并没有修复一个可稳定复现的“删错元素”问题。两者都会移动后续所有元素，时间复杂度都是 O(n)。如果出题人认为重复内容会导致 `Remove(_logs[0])` 删除别的位置，那么这个预设结论是不成立的。

真正的问题包括：

- 频繁从 `List` 头部删除会不断移动元素；
- 如果初始列表已经远超 100，单次 `if` 不能立刻恢复到上限；
- `List<T>` 不是线程安全容器，多线程写日志时会发生竞态。

先进先出的日志容量更适合使用 `Queue<string>`：

```csharp
private const int MaxLogCount = 100;
private readonly Queue<string> _logs = new Queue<string>(MaxLogCount);

public void AddLog(string message)
{
    if (_logs.Count == MaxLogCount)
        _logs.Dequeue();

    _logs.Enqueue(message);
}
```

如果日志量很大且希望完全避免头删和扩容，可使用固定长度环形缓冲区。若会从后台线程写入，则还需要锁或专门的线程安全队列；仅把 `Remove` 改成 `RemoveAt` 不能解决这些问题。

---

## 第 10 题：手写对象池

栈适合保存空闲对象，获取和归还都是 O(1)。同时使用集合防止同一对象被重复归还：

```csharp
public sealed class GameObjectPool
{
    private readonly GameObject _prefab;
    private readonly Transform _root;

    private readonly Stack<GameObject> _inactive = new Stack<GameObject>();
    private readonly HashSet<GameObject> _inPool = new HashSet<GameObject>();
    private readonly HashSet<GameObject> _owned = new HashSet<GameObject>();

    public GameObjectPool(GameObject prefab, Transform root)
    {
        _prefab = prefab;
        _root = root;
    }

    public GameObject Get()
    {
        GameObject go = null;

        while (_inactive.Count > 0 && go == null)
        {
            go = _inactive.Pop();
            _inPool.Remove(go);
        }

        if (go == null)
        {
            go = UnityEngine.Object.Instantiate(_prefab);
            _owned.Add(go);
        }

        go.transform.SetParent(null, false);
        go.SetActive(true);
        return go;
    }

    public void Release(GameObject go)
    {
        if (go == null)
            return;

        if (!_owned.Contains(go))
            throw new InvalidOperationException("The object does not belong to this pool.");

        if (!_inPool.Add(go))
        {
            Debug.LogWarning("The object has already been released.");
            return;
        }

        go.SetActive(false);
        go.transform.SetParent(_root, false);
        _inactive.Push(go);
    }
}
```

如果同一对象被 `Release` 两次而不做保护，容器中会出现两个相同引用。之后连续两次 `Get` 会把同一个实例发给两个调用者，产生非常隐蔽的状态覆盖问题。

生产级对象池还可以增加：预热、最大容量、超额销毁、获取/归还时的状态重置接口、对象归属标记、场景卸载清理、统计和泄漏检测。Unity 对象的启用、停用和实例化也必须在主线程执行。

---

## 第 11 题：帧循环与触发检测

保存上一帧是否在区域内，只在状态发生变化时打印：

```csharp
public class CircleAreaWatcher : MonoBehaviour
{
    [SerializeField] private Transform _player;
    [SerializeField] private Vector3 _center;
    [SerializeField] private float _radius;

    private bool _initialized;
    private bool _wasInside;

    private void Update()
    {
        Vector3 delta = _player.position - _center;
        bool isInside = delta.sqrMagnitude <= _radius * _radius;

        if (!_initialized)
        {
            _initialized = true;
            _wasInside = isInside;

            if (isInside)
                Debug.Log("Enter");

            return;
        }

        if (isInside == _wasInside)
            return;

        _wasInside = isInside;
        Debug.Log(isInside ? "Enter" : "Exit");
    }
}
```

这里约定玩家启动时已在区域内，则首帧打印一次 `Enter`；如果需求是“初始状态不算进入”，只需在初始化分支记录状态而不打印。边界使用 `<=`，即刚好位于圆周上也算区域内。

---

## 第 12 题：引导手指系统

可以把引导实现为数据驱动的有限状态机。每个步骤至少包含：稳定的步骤 ID、进入条件、目标界面、目标控件定位信息、点击完成条件、是否允许跳过，以及下一步骤或分支。运行时流程可概括为：

```text
读取当前步骤
→ 等待前置条件和目标界面就绪
→ 解析目标控件
→ 必要时滚动到可见区域
→ 显示手指并订阅目标点击
→ 点击后隐藏手指、退订事件
→ 持久化下一步骤
→ 进入下一步
```

### 1. 目标按钮在滚动列表中且当前不可见

先通过稳定的数据 ID 找到对应列表数据，而不是依赖易变化的层级路径。让列表滚动到目标位置，等待布局和滚动完成后，再取得目标项的 `RectTransform` 并显示手指。虚拟列表中目标项可能尚未实例化，所以需要由列表提供 `ScrollToItem(id)` 和“目标视图已生成”的完成事件。

### 2. 目标界面尚未打开，按钮对象不存在

该步骤不应立即报错或不断按帧查找。引导状态机进入等待状态，订阅界面打开或目标注册事件；界面创建后由 UI 系统把目标注册给引导系统。可选步骤可以在超时后跳过，强制步骤则保持暂停并记录诊断信息。等待结束或步骤取消时必须退订事件。

### 3. 玩家进行到第 5 步时直接杀进程，下次继续第 5 步

应保存引导 ID、配置版本、当前步骤的稳定 ID，以及分支选择或该步骤依赖的少量业务状态。为了下次仍从第 5 步开始，可以在第 4 步完成、准备进入第 5 步时，先原子地保存 `currentStepId = 5`，再展示第 5 步。

不要只依赖 `OnApplicationQuit`，因为杀进程、崩溃和断电时它不一定执行。进度应在每次步骤切换时立即写入本地可靠存储；需要跨设备时再同步到服务端。步骤的进入和完成逻辑还应尽量幂等，防止恢复时重复发奖励或重复修改业务数据。

---

## 总结

这套题主要考察三类能力：C# 语义是否扎实、能否识别 Unity 生命周期和异步竞态、能否把一次性代码改造成生命周期明确且可扩展的工程方案。第 1 题第 3 问和第 9 题尤其需要对题面保持质疑，不能为了迎合预设答案而给出技术上错误的结论。
