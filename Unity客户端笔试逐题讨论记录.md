# Unity 客户端笔试逐题讨论记录

本文保存逐题讨论过程中形成的理解、代码和最终结论。后续题目继续追加到这里。

| 题号 | 主题 | 当前状态 |
|---|---|---|
| 1 | 委托与事件 | 已讨论 |
| 2 | 背包列表刷新 | 已讨论 |
| 3 | UGUI 点击穿透 | 已讨论 |
| 4 | 权重随机 | 已讨论 |
| 5 | 引导管理器 | 已讨论 |
| 6 | 值类型与引用类型传参 | 已讨论 |
| 7 | 异步回调时序 | 已讨论 |
| 8 | 扇形范围判定 | 已讨论 |
| 9 | 日志容量 | 已讨论 |
| 10 | 手写对象池 | 已讨论 |
| 11 | 帧循环与触发检测 | 已讨论 |
| 12 | 引导手指系统 | 待讨论 |

## 第 1 题：委托与事件

### 1. `Action<int>` 是什么

`Action<int>` 本身就是 .NET 提供的委托类型，签名是：

```csharp
void Method(int value)
```

它可以近似类比为 C++ 的 `std::function<void(int)>`。下面的代码声明的是一个公开的委托字段：

```csharp
public Action<int> OnHpChanged;
```

它不是因为“没有写类型而默认成为 delegate”；`Action<int>` 就是它的类型，而这个类型本身属于 delegate。

普通委托字段允许外部执行：

```csharp
player.OnHpChanged = PlayHitEffect;  // 替换整个调用列表
player.OnHpChanged += RefreshHpBar;  // 追加监听
player.OnHpChanged = null;           // 清空
player.OnHpChanged?.Invoke(100);     // 外部主动调用
```

### 2. 普通委托字段与事件的区别

改成事件：

```csharp
public event Action<int> OnHpChanged;
```

`Action<int>` 仍然是事件使用的委托类型，`event` 负责限制外部访问。类外部只能：

```csharp
player.OnHpChanged += RefreshHpBar;
player.OnHpChanged -= RefreshHpBar;
```

类外部不能赋值、清空或调用事件，只有声明事件的 `Player` 可以触发：

```csharp
OnHpChanged?.Invoke(_hp);
```

因此，原题只有在声明为公开委托字段时，B 使用 `=` 覆盖 A 的监听这一运行时问题才成立。如果原代码本来就是 `event Action<int>`，B 的赋值在编译期就会报错。

不同场景表现不同，通常来自 A、B 初始化先后顺序、对象激活和实例化时机，以及 `Player` 是否跨场景常驻。如果题面同时声称“B 一定比 A 晚初始化”又说“部分场景正常”，题面本身不严谨。

### 3. 需要得到 bool 时

按题目的直接预期，可以使用返回 `bool` 的委托：

```csharp
public event Func<int, bool> CheckImmunity;
```

```csharp
bool immune = CheckImmunity?.Invoke(damage) ?? false;
```

这在语法上完全成立。但多个监听者同时存在时，所有监听者都会执行，直接 `Invoke` 只能得到最后一个监听者的返回值：

```csharp
CheckImmunity += _ => true;
CheckImmunity += _ => false;

bool immune = CheckImmunity.Invoke(damage); // false
```

因此必须明确采用任意一个为真、全部为真、最后一个结果或优先级等聚合规则。

另一种更符合标准事件模式的方案是使用 `EventHandler<TEventArgs>`。`EventHandler` 固定返回 `void`，但所有监听者共同修改同一个事件参数：

```csharp
public sealed class DamageEventArgs : EventArgs
{
    public int Damage { get; }
    public bool IsImmune { get; private set; }

    public DamageEventArgs(int damage)
    {
        Damage = damage;
    }

    public void PreventDamage()
    {
        IsImmune = true;
    }
}
```

```csharp
public event EventHandler<DamageEventArgs> DamageChecking;

public void TakeDamage(int damage)
{
    var args = new DamageEventArgs(damage);
    DamageChecking?.Invoke(this, args);

    if (args.IsImmune)
        return;

    _hp -= damage;
}
```

这种写法相当于“任意监听者都可以否决本次伤害”。`IsImmune` 只能通过 `PreventDamage()` 从 `false` 变成 `true`，后面的监听者不能撤销前面的结果。

最终结论：

- `event Func<int, bool>` 可以直接取得返回值，但多监听者时要自行聚合；
- `event EventHandler<DamageEventArgs>` 不直接返回值，而是通过共享上下文汇总决策；
- “是否免疫”应该在扣血前判断，不应复用扣血后的 `OnHpChanged` 通知。

## 第 2 题：背包列表刷新

### 1. 原代码

```csharp
public class BagPanel : MonoBehaviour
{
    [SerializeField] private Transform _content;
    [SerializeField] private BagItemView _itemPrefab;

    public void Refresh(List<ItemData> items)
    {
        foreach (var data in items)
        {
            var view = Instantiate(_itemPrefab, _content);
            view.Bind(data);
        }
    }
}
```

假设连续三次传入：

```text
第一次：A
第二次：A、B
第三次：A、B、C
```

旧对象没有删除，最终 UI 中会出现：

```text
A、A、B、A、B、C
```

### 2. 基础正确性修复

记录已经生成的视图，每次重新生成前删除旧视图：

```csharp
private readonly List<BagItemView> _views = new List<BagItemView>();

public void Refresh(List<ItemData> items)
{
    foreach (var view in _views)
        Destroy(view.gameObject);

    _views.Clear();

    foreach (var data in items)
    {
        var view = Instantiate(_itemPrefab, _content);
        view.Bind(data);
        _views.Add(view);
    }
}
```

功能上正确，但高频刷新时会造成大量实例化、销毁、GC 和布局重建。

`Bind` 不是 Unity 内置方法，而是 `BagItemView` 自己定义的数据绑定方法，例如：

```csharp
public void Bind(ItemData data)
{
    _data = data;
    _icon.sprite = data.Icon;
    _nameText.text = data.Name;
    _countText.text = data.Count.ToString();
}
```

如果视图会重复绑定，按钮监听应只在 `Awake` 中注册一次，点击时读取当前 `_data`，避免每次 `Bind` 累积新的监听器。

### 3. 高频刷新方案

第一层优化是缓存视图，数量不足时才创建，多余项隐藏而不销毁：

```csharp
public void Refresh(IReadOnlyList<ItemData> items)
{
    while (_views.Count < items.Count)
        _views.Add(Instantiate(_itemPrefab, _content));

    for (int i = 0; i < items.Count; i++)
    {
        _views[i].gameObject.SetActive(true);
        _views[i].Bind(items[i]);
    }

    for (int i = items.Count; i < _views.Count; i++)
        _views[i].gameObject.SetActive(false);
}
```

如果每 0.1 秒刷新 200 项，仅复用对象仍会每秒执行约 2000 次 `Bind`。进一步采用差量更新：第一次打开界面接收完整快照，后续只接收变化列表。

```csharp
public enum BagChangeType
{
    Add,
    Update,
    Delete
}

public struct BagChange
{
    public BagChangeType Type;
    public int ItemId;
    public ItemData Data;
}
```

```csharp
private readonly Dictionary<int, BagItemView> _viewById =
    new Dictionary<int, BagItemView>();

public void ApplyChanges(IReadOnlyList<BagChange> changes)
{
    foreach (var change in changes)
    {
        switch (change.Type)
        {
            case BagChangeType.Add:
                AddItem(change.ItemId, change.Data);
                break;
            case BagChangeType.Update:
                UpdateItem(change.ItemId, change.Data);
                break;
            case BagChangeType.Delete:
                DeleteItem(change.ItemId);
                break;
        }
    }
}
```

删除时把视图放回对象池，新增时优先复用。若列表顺序会变化，还需要携带 `Index` 或增加 `Move` 类型。更大的滚动列表应使用虚拟列表，只维护可视区域附近的少量 UI 项。

## 第 3 题：UGUI 点击穿透

UGUI 和场景点击通常属于两套独立系统：

```text
UGUI：EventSystem + GraphicRaycaster
场景：Camera.ScreenPointToRay + Physics.Raycast
```

Button 响应点击不会自动阻止另一段 `Update` 中的场景射线，所以场景点击逻辑必须先检查指针是否位于 UI 上：

```csharp
using UnityEngine.EventSystems;

private void Update()
{
    if (!Input.GetMouseButtonDown(0))
        return;

    if (EventSystem.current != null &&
        EventSystem.current.IsPointerOverGameObject())
    {
        return;
    }

    Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

    if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, _groundMask))
        MoveTo(hit.point);
}
```

移动端要传递触摸的 `fingerId`：

```csharp
Touch touch = Input.GetTouch(0);

if (EventSystem.current.IsPointerOverGameObject(touch.fingerId))
    return;
```

LayerMask 应当用于限制场景物理射线只命中地面，但不能单独解决 UI 点击穿透。Screen Space Overlay UI 通常没有 Collider，也不参与 `Physics.Raycast`。

判断可能失效或不符合预期的情况：

- 移动端没有传正确的 `fingerId`；
- 没有 `EventSystem`、输入模块或 `GraphicRaycaster`；
- UI 的 `Raycast Target` 被关闭；
- 父级 `CanvasGroup.blocksRaycasts` 被关闭；
- 判断发生在错误的输入阶段；
- World Space Canvas 没有配置正确的事件相机；
- 透明 Image 开启 Raycast Target，意外挡住其他点击；
- 同时存在多套输入系统或多点触摸却只检查其中一个指针。

UGUI 能响应点击通常需要：对象激活、可射线命中的 `Graphic`、Canvas 的 `GraphicRaycaster`、场景中的 `EventSystem` 和正确输入模块、父级允许射线与交互、Button 本身可交互，并且没有被其他 UI 图形遮挡。

## 第 4 题：权重随机

### 1. 固定三种形状

固定 `50 / 30 / 20` 且总和为 100 时，可以使用累计区间：

```csharp
private static readonly int[] Weights = { 50, 30, 20 };

public static EShape GetRandomShape()
{
    int value = Random.Range(0, 100);

    if (value < Weights[0])
        return EShape.Circle;
    else if (value < Weights[0] + Weights[1])
        return EShape.Square;
    else
        return EShape.Triangle;
}
```

整数版 `Random.Range(0, 100)` 返回 `0～99`，三个区间分别有 50、30、20 个整数。

### 2. 动态形状与配置权重

把形状和权重做成 ScriptableObject 配置，由调用组件把配置数组传给随机函数：

```csharp
public class EShape : ScriptableObject
{
    public enum Shape
    {
        Circle,
        Square,
        Triangle,
        Fourth,
        Error
    }

    public Shape shape;

    [Min(0)]
    public int Weights;
}
```

最终采用从总权重末尾向前划分区间的算法：

```csharp
public static EShape.Shape GetRandomShape(EShape[] eShapes)
{
    int sumWeights = 0;

    foreach (var item in eShapes)
        sumWeights += item.Weights;

    if (sumWeights == 0)
        return EShape.Shape.Error;

    int randomValue = Random.Range(0, sumWeights);

    for (int i = eShapes.Length - 1; i >= 0; i--)
    {
        sumWeights -= eShapes[i].Weights;

        if (randomValue >= sumWeights)
            return eShapes[i].shape;
    }

    return EShape.Shape.Error;
}
```

这里假设配置系统已经保证数组有效、元素非空、权重不为负。`[Min(0)]` 允许单项权重为零；零权重项不会被选中。全部为零时没有有效随机结果，所以返回 `Error`。校验也可以在配置加载阶段统一完成，不必每次随机时重复执行。

### 3. 连续两次不能相同

保存上一次形状，在计算总权重和抽取时排除它：

```csharp
public static class ShapeContext
{
    private static EShape.Shape _lastShape = EShape.Shape.Error;

    public static EShape.Shape GetRandomShape(EShape[] eShapes)
    {
        int sumWeights = 0;

        foreach (var item in eShapes)
        {
            if (item.shape != _lastShape)
                sumWeights += item.Weights;
        }

        if (sumWeights == 0)
            return EShape.Shape.Error;

        int randomValue = Random.Range(0, sumWeights);

        for (int i = eShapes.Length - 1; i >= 0; i--)
        {
            if (eShapes[i].shape == _lastShape)
                continue;

            sumWeights -= eShapes[i].Weights;

            if (randomValue >= sumWeights)
            {
                _lastShape = eShapes[i].shape;
                return eShapes[i].shape;
            }
        }

        return EShape.Shape.Error;
    }

    public static void Reset()
    {
        _lastShape = EShape.Shape.Error;
    }
}
```

这种排除后再按权重随机的方案不会因为反复重抽而出现死循环。如果除上一次结果外没有其他正权重形状，要求本身无法满足，函数返回 `Error`。

静态 `_lastShape` 表示所有调用者共享一条随机历史。如果存在多个独立生成器，应把上次结果分别保存在各自的实例中。

## 第 5 题：引导管理器

原代码的主要隐患：

1. `Instance` 是公开字段，外部可以随意赋值；`Awake` 也没有检测重复实例，后创建的管理器会覆盖原实例；
2. 订阅全局静态事件后没有退订，可能造成重复回调、对象不能释放或已销毁对象仍被调用；
3. 没有判断 `targetButton` 是否为空；
4. 每次升级都直接调用 `AddComponent<GuideFinger>()`，同一个按钮会不断累积多个引导组件。

修复示例：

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

`private set` 只阻止外部覆盖单例，并不能代替 `Awake` 中的重复实例判断。如果该管理器并不需要跨场景常驻，则不应调用 `DontDestroyOnLoad`，但仍要明确实例和事件订阅的生命周期。

## 第 6 题：值类型与引用类型传参

C# 默认按值传参。`struct` 参数复制整个结构体；`class` 参数复制对象引用。可以近似对应到 C++：

| C# 声明 | 默认传参效果 | C++ 近似理解 |
|---|---|---|
| `struct` | 复制整个值 | `void F(T value)` |
| `ref struct参数` | 操作原变量 | `void F(T& value)` |
| `class` | 复制对象引用 | `void F(T* value)` |
| `ref class参数` | 可以替换外部引用 | `void F(T*& value)` |

`LevelResult` 为结构体时，传入 `Settle` 会得到一份浅复制：

```text
原 result                         Settle 中的副本
├─ Star = 1                       ├─ Star = 1
├─ Rank ───→ "C"                  ├─ Rank ───→ "C"
└─ Bag ─────→ RewardBag           └─ Bag ─────→ 同一个 RewardBag
                   Coin = 100
```

- `Star` 是值字段，副本修改不影响原结构体；
- `string` 虽然是引用类型，但不可变，`Rank += "+"` 创建新字符串并把新引用赋给副本字段，原结构体仍指向 `"C"`；
- `Bag` 是引用字段，浅复制后两个字段仍指向同一个可变 `RewardBag`，修改 `Coin` 对原对象可见。

因此 `LevelResult` 为 `struct` 时：

```text
Star     = 1
Rank     = "C"
Bag.Coin = 150
```

改成 `class` 后，函数内外的引用指向同一个 `LevelResult` 对象，因此：

```text
Star     = 3
Rank     = "C+"
Bag.Coin = 150
```

不要把区别简单记成“结构体一定在栈、类一定在堆”；本题考查的是复制和传参语义。

## 第 7 题：异步回调时序

`LoadIconAsync` 只负责发起异步加载，然后立刻返回。原代码会在资源尚未加载完成时执行：

```csharp
_iconImage.sprite = _icon;
_iconImage.SetNativeSize();
```

此时 `_icon` 仍然是 `null` 或上一次的旧头像。若干帧后回调虽然给 `_icon` 赋了新值，却没有再次更新 UI。

正确做法是在异步完成回调中使用结果：

```csharp
public void ShowHero(int heroId)
{
    LoadIconAsync(heroId, sprite =>
    {
        if (sprite == null)
            return;

        _iconImage.sprite = sprite;
        _iconImage.SetNativeSize();
    });
}
```

快速点击多个英雄时，请求的完成顺序不一定等于发起顺序。例如先点 A、后点 B，B 先完成后显示 B，较慢的 A 随后完成又把 UI 改回 A。可以使用请求版本号丢弃过期结果：

```csharp
private int _requestVersion;

public void ShowHero(int heroId)
{
    int currentVersion = ++_requestVersion;

    LoadIconAsync(heroId, sprite =>
    {
        if (currentVersion != _requestVersion)
            return;

        if (!isActiveAndEnabled || sprite == null)
            return;

        _iconImage.sprite = sprite;
        _iconImage.SetNativeSize();
    });
}

private void OnDisable()
{
    // 面板关闭时使全部未完成请求失效。
    _requestVersion++;
}
```

版本号只能忽略过期结果，不能真正取消底层加载。使用支持取消和释放的资源系统时，还应保存请求句柄，在切换或关闭面板时取消请求并释放资源。

## 第 8 题：扇形范围判定

扇形命中需要同时满足两个条件：目标的水平距离不超过半径，目标方向与角色正前方的夹角不超过总张角的一半。`angle` 是总张角，例如总张角为 90 度时，正前方左右各允许 45 度。

容易理解的实现：

```csharp
public static bool IsInSector(
    Vector3 point,
    Vector3 center,
    Vector3 forward,
    float radius,
    float angle)
{
    Vector3 toPoint = point - center;

    // 忽略高度，只在 XZ 平面判断。
    toPoint.y = 0f;
    forward.y = 0f;

    bool inRadius = toPoint.magnitude <= radius;
    bool inAngle =
        Vector3.Angle(forward, toPoint) <= angle * 0.5f;

    return inRadius && inAngle;
}
```

大量目标需要每帧检测时，使用平方距离避免距离开方，并用点积和余弦阈值代替 `Vector3.Angle` 的反余弦计算：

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

    // 目标位于扇形顶点，约定为命中。
    if (distanceSqr <= Mathf.Epsilon)
        return true;

    if (forward.sqrMagnitude <= Mathf.Epsilon)
        return false;

    if (angle >= 360f)
        return true;

    float dot = Vector3.Dot(
        forward.normalized,
        toPoint.normalized);

    float cosHalfAngle = Mathf.Cos(
        angle * 0.5f * Mathf.Deg2Rad);

    return dot >= cosHalfAngle;
}
```

点积在方向相同时为 1、垂直时为 0、相反时为 -1。总张角 90 度时，半角为 45 度，余弦阈值约为 0.707；点积大于等于该阈值即位于角度范围内。

边界约定包括：负半径或负角度返回失败；目标位于顶点时认为命中；零朝向无法定义扇形方向；360 度及以上在半径内均命中；刚好处在圆周或角度边界上也算命中。检测多个目标时可以提前缓存水平单位朝向、半径平方和半角余弦。

## 第 9 题：日志容量

原代码：

```csharp
private List<string> _logs = new List<string>();

public void AddLog(string msg)
{
    _logs.Add(msg);

    if (_logs.Count > 100)
        _logs.Remove(_logs[0]);
}
```

在单线程、列表从空开始且只有 `AddLog` 能修改它的前提下，这段代码没有功能性错误。`_logs.Remove(_logs[0])` 会从索引 0 开始查找传入的值，而索引 0 本身必然是第一个匹配项，所以即使存在重复字符串也仍然会删除首项。

改成：

```csharp
_logs.RemoveAt(0);
```

语义更加直接，也省去了按值查找，但结果与原代码相同。两种写法都需要移动后续元素，仍然是 O(n)；`List<T>` 也仍然不是线程安全容器。因此该修改主要改善表达，并没有解决头删性能或并发问题。

更适合先进先出日志的是带锁的 `Queue<string>`：

```csharp
private const int MaxLogCount = 100;

private readonly Queue<string> _logs =
    new Queue<string>(MaxLogCount);

private readonly object _logLock = new object();

public void AddLog(string msg)
{
    lock (_logLock)
    {
        if (_logs.Count >= MaxLogCount)
            _logs.Dequeue();

        _logs.Enqueue(msg);
    }
}
```

`new Queue<string>(MaxLogCount)` 中的参数只是初始容量，不是最大容量，仍需通过 `Count` 主动维持上限。`Queue<T>` 内部使用循环数组，`Dequeue` 不需要移动全部元素。

严谨结论：如果出题人把“重复字符串会导致 `Remove(_logs[0])` 删错位置”作为预设 Bug，该结论并不成立。这题真正可讨论的是容器选择、复杂度和并发安全。

## 第 10 题：手写对象池

使用 `Stack<GameObject>` 保存空闲对象，`Push` 和 `Pop` 都是 O(1)；使用 `HashSet<GameObject>` 保存当前已经回收的对象，防止同一个对象被重复 `Release`。

重复回收如果不加保护，同一个引用会在容器中出现两次，之后连续两次 `Get` 会把同一个 `GameObject` 交给两个调用者，造成位置、状态和生命周期互相覆盖。

最终实现还加入了预热、最大空闲容量和空闲数量统计：

```csharp
using System.Collections.Generic;
using UnityEngine;

public sealed class GameObjectPool
{
    private const int DefaultPoolSize = 100;

    private readonly GameObject _prefab;
    private readonly Transform _root;
    private readonly int _maxCount;

    private readonly Stack<GameObject> _pool =
        new Stack<GameObject>();

    private readonly HashSet<GameObject> _inPool =
        new HashSet<GameObject>();

    public int PoolCount => _pool.Count;

    public GameObjectPool(
        GameObject prefab,
        Transform root,
        int maxCount = DefaultPoolSize)
    {
        _prefab = prefab;
        _root = root;
        _maxCount = maxCount;

        HotPrepare(_maxCount / 2);
    }

    private void HotPrepare(int count)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject gameObject =
                UnityEngine.Object.Instantiate(_prefab);

            gameObject.SetActive(false);
            gameObject.transform.SetParent(_root, false);

            _inPool.Add(gameObject);
            _pool.Push(gameObject);
        }
    }

    public GameObject Get()
    {
        GameObject gameObject;

        if (_pool.Count > 0)
        {
            gameObject = _pool.Pop();
            _inPool.Remove(gameObject);
        }
        else
        {
            gameObject =
                UnityEngine.Object.Instantiate(_prefab);
        }

        gameObject.transform.SetParent(null, false);
        gameObject.SetActive(true);

        return gameObject;
    }

    public void Release(GameObject gameObject)
    {
        if (gameObject == null)
            return;

        if (!_inPool.Add(gameObject))
        {
            Debug.LogWarning("已经回收了");
            return;
        }

        if (PoolCount >= _maxCount)
        {
            _inPool.Remove(gameObject);
            UnityEngine.Object.Destroy(gameObject);
            return;
        }

        gameObject.SetActive(false);
        gameObject.transform.SetParent(_root, false);

        _pool.Push(gameObject);
    }
}
```

该类是普通 C# 类，不继承 `MonoBehaviour`，因为 `MonoBehaviour` 不能通过带参数构造函数配合 `new` 创建。Unity 对象的实例化、激活和 Transform 操作必须在主线程执行，因此不需要 `ConcurrentBag`，也不能通过后台线程预热；预热量很大时可以使用主线程协程分帧创建。

最大容量表示最多保存多少空闲对象。池已满时，先取消 HashSet 中的回收标记，再 `Destroy` 多余对象。`Destroy` 会在当前帧结束时执行，不应使用运行时的 `DestroyImmediate`。

进一步可扩展：对象归属检查、获取/归还状态重置接口、清空池、销毁失效引用、命中率和峰值统计，以及大量预热时的分帧创建。

## 第 11 题：帧循环与触发检测

每帧计算玩家当前是否位于区域内，并保存上一帧状态。只有当前状态与上一帧状态不同时才输出事件：

```csharp
[SerializeField] private Transform _player;
[SerializeField] private Vector3 _center;
[SerializeField] private float _radius;

private bool _wasInside;

private void Update()
{
    Vector3 offset = _player.position - _center;

    bool isInside =
        offset.sqrMagnitude <= _radius * _radius;

    if (isInside == _wasInside)
        return;

    _wasInside = isInside;
    Debug.Log(isInside ? "Enter" : "Exit");
}
```

状态转换只有两种：上一帧在外、当前帧在内时输出 `Enter`；上一帧在内、当前帧在外时输出 `Exit`。停留期间状态不变，因此不会重复打印。

`isInside` 和 `isOuter` 永远互为相反值，只保存一个 bool 可以避免两者同时为真或同时为假的非法状态。使用平方距离避免每帧计算平方根。默认 `_wasInside` 为 `false`，玩家初始在外时不打印，初始在内时第一帧打印一次 `Enter`；如果产品希望初始状态不触发事件，应在正式检测前单独初始化上一帧状态。
