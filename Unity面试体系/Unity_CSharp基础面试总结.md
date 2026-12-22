# Unity C# 基础面试总结

## 1. 值类型与引用类型

值类型变量通常直接保存数据，赋值时复制值：

```csharp
int a = 10;
int b = a;
b = 20; // a 仍然是 10
```

常见值类型：`int`、`float`、`bool`、`enum`、`struct`、`Vector3`。

引用类型变量保存对象引用，赋值时复制引用：

```csharp
Player b = a;
b.health = 0; // a 和 b 指向同一个对象
```

常见引用类型：`class`、数组、`string`、委托和接口引用。

## 2. class 与 struct

| class | struct |
|---|---|
| 引用类型 | 值类型 |
| 支持类继承 | 不支持继承其他结构体或类 |
| 适合有身份和生命周期的对象 | 适合体积较小的数据组合 |
| 变量通常保存引用 | 变量通常直接保存数据 |

不要因为结构体是值类型就认为它永远在栈上，实际存放位置取决于它所在的上下文。

## 3. 封装、继承、接口和多态

```csharp
public interface IDamageable
{
    void TakeDamage(int damage);
}

public abstract class Character : MonoBehaviour
{
    public abstract void Attack();
}

public class Player : Character, IDamageable
{
    public override void Attack() { }
    public void TakeDamage(int damage) { }
}
```

- 抽象类可以保存状态和提供默认实现；
- 接口用于描述能力，一个类可以实现多个接口；
- Unity 通常优先使用组件组合和接口，避免过深继承。

### 虚方法的继承与重写

父类使用 `virtual` 声明允许子类改写的方法，子类使用 `override` 提供自己的实现：

```csharp
public class Enemy : MonoBehaviour
{
    protected int health = 100;

    public virtual void TakeDamage(int damage)
    {
        health -= damage;
        Debug.Log($"普通敌人受到{damage}点伤害");
    }
}

public class Boss : Enemy
{
    public override void TakeDamage(int damage)
    {
        int realDamage = damage / 2;

        // 调用父类原来的扣血逻辑。
        base.TakeDamage(realDamage);

        Debug.Log("Boss拥有50%减伤");
    }
}
```

即使变量类型是父类，只要实际对象是Boss，调用虚方法时仍执行Boss的override：

```csharp
Enemy enemy = boss;
enemy.TakeDamage(100); // 执行Boss.TakeDamage，实际扣除50
```

- `virtual`：父类提供默认实现，并允许子类重写；
- `override`：真正重写父类虚方法，形成运行时多态；
- `base.TakeDamage(...)`：在子类中调用父类实现，可选；
- `abstract`：父类只规定方法签名，没有默认实现，具体子类必须重写；
- `new`：只是隐藏同名方法，不是虚方法重写，应与override区分。

### C# 继承与 C++ 继承的常见区别

- C# 类只能继承一个直接父类，但可以实现多个接口；C++ 支持多重类继承；
- C# 要求父类成员声明为 `virtual` 或 `abstract`，子类才能用 `override` 重写；C++ 也需要虚函数实现运行时多态；
- C# 的类实例通常通过引用使用，由 GC 管理托管内存；C++ 既可按值创建对象，也可使用指针或引用，并常通过 RAII 和析构函数管理资源；
- C# 没有 C++ 那样的头文件、指针多态和多继承布局问题，但仍要区分字段隐藏 `new` 与真正重写 `override`。

在 Unity 中，脚本组件通常更适合“MonoBehaviour + 接口 + 组合”，而不是建立很深的角色继承树。

## 4. ref、out 和 in

- `ref`：调用前必须赋值，方法可以读取和修改；
- `out`：调用前不必赋值，方法必须赋值；
- `in`：按引用只读传递，适合避免复制较大的结构体。

### out参数的本质

`out`表示“这个参数主要由方法负责产出”。方法不是把实参的值复制进来使用，而是取得调用者变量的存储位置，并在返回前把结果写回去：

```csharp
private bool TryDivide(
    float left,
    float right,
    out float result)
{
    if (Mathf.Approximately(right, 0f))
    {
        result = 0f; // 即使失败，out参数也必须赋值。
        return false;
    }

    result = left / right;
    return true;
}

private void Start()
{
    if (TryDivide(10f, 2f, out float answer))
    {
        Debug.Log(answer); // 5
    }
}
```

这里同时得到两个结果：

- 普通返回值 `bool` 表示是否成功；
- `out float answer` 接收成功时算出的具体数据。

Unity射线使用相同设计：

```csharp
bool isHit = Physics.Raycast(
    ray,
    out RaycastHit hit,
    100f,
    targetLayer);

if (isHit)
{
    Debug.Log(hit.point);
}
```

`Physics.Raycast`的bool表示有没有命中；`out RaycastHit hit`把命中的物体、位置、法线、距离等详细信息写给调用者。调用处也必须写 `out`，可以直接声明变量 `out RaycastHit hit`，已有变量则写 `out hit`；不需要结果时可写 `out _` 丢弃。

编译器要求方法在每条正常返回路径上都为out参数赋值。`out`不是额外的普通return，也不是只对引用类型有效；int、Vector3、RaycastHit等值类型同样可以通过out写回。

### out和ref的区别

```csharp
int a;
CreateValue(out a); // 调用前可以没有值；方法必须写入。

int b = 10;
ModifyValue(ref b); // 调用前必须有值；方法可以读取并修改。
```

记忆：`out`偏向“从方法往外输出”，`ref`偏向“把已有值带进去并允许方法原地修改”。

注意，方法参数中的 `out RaycastHit hit` 与泛型声明中的 `IEnumerable<out T>` 不是同一个功能：前者是参数写回，后者是泛型协变标记。

```csharp
bool TryGetPlayer(int id, out Player player)
{
    return players.TryGetValue(id, out player);
}
```

## 5. 委托、Action、Func 和 event

```csharp
Action<int> onHealthChanged;       // 接收 int，无返回值
Func<int, int, int> calculate;     // 接收两个 int，返回 int
public event Action OnPlayerDied;  // 发布订阅事件
```

`event` 对委托增加了发布限制：外部通常只能 `+=` 和 `-=`，只有声明它的类可以触发。

普通 C# 事件不是消息队列。调用 `OnPlayerDied?.Invoke()` 时，订阅者默认会在当前线程按照委托调用列表同步执行；如果需要延迟到以后处理、切换线程或限制每帧消费数量，必须另外实现队列或调度器。

```csharp
private void OnEnable()  => player.Died += HandleDied;
private void OnDisable() => player.Died -= HandleDied;
```

## 6. 泛型与集合

```csharp
List<Enemy> enemies = new();
Dictionary<int, Item> items = new();
HashSet<int> unlockedIds = new();
Queue<TaskData> queue = new();
Stack<State> states = new();
```

- `List`：有顺序、按索引访问；
- `Dictionary`：按键快速查找；
- `HashSet`：保存不重复元素；
- `Queue`：先进先出；
- `Stack`：后进先出。

Unity Inspector 默认不能直接序列化普通 `Dictionary`。

## 7. 装箱、闭包和 GC

装箱是把值类型转换成 `object` 或接口引用：

```csharp
object value = 10;
```

可能产生托管堆分配。其他常见分配来源包括：

- 每帧创建数组、集合和字符串；
- LINQ 返回的新集合或迭代器；
- 捕获局部变量的 Lambda；
- 协程状态机和部分等待对象；
- `Instantiate` 与大量临时对象。

不能只凭经验判断，应该通过 Profiler 的 `GC.Alloc` 定位。

## 8. async、协程和线程

- 协程：主线程分段执行，适合按帧流程；
- `async/await`：适合网络、文件和 SDK 异步等待，不等于自动创建线程；
- 后台线程/Job：适合纯计算，不能随意访问大部分 Unity API。

UniTask 的 `await`、PlayerLoop、取消与资源加载执行链详见 [Unity UniTask 面试总结](Unity_UniTask面试总结.md)。

## 9. Unity Object 的 null

`UnityEngine.Object` 重载了相等比较。对象被 `Destroy` 后，托管包装对象可能仍然存在，但 Unity 比较结果表现为 `null`。

```csharp
if (target == null)
    return;
```

这与普通 C# 引用的 `null` 语义不完全相同。

## 10. Unity 序列化与 Inspector

Unity 默认主要序列化字段，而不是普通 C# 属性。常见写法：

```csharp
[SerializeField] private int maxHealth = 100;
[NonSerialized] public int runtimeCounter;
```

常见规则：

- `public` 字段通常会被序列化，`private` 字段可使用 `[SerializeField]`；
- `static`、`const`、普通属性和委托通常不会按普通字段方式序列化；
- 自定义类或结构体通常需要 `[Serializable]`；
- Unity 默认不直接序列化普通 `Dictionary`；
- UnityEngine.Object 字段保存的是对资源或场景对象的引用；
- `[SerializeReference]` 可用于托管引用和多态数据，但需要理解类型变更与版本迁移风险。

Inspector 中显示出来不代表运行时修改会自动保存回 Prefab 或 ScriptableObject 资源。场景、Prefab、序列化资源与玩家存档是不同的数据生命周期。

## 11. 字符串插值

字符串前加 `$` 后，可以把变量或表达式写进 `{}`：

```csharp
int score = 120;
string playerName = "刘工";

string message = $"玩家：{playerName}，分数：{score}";
Debug.Log(message);
```

常用格式：

```csharp
float time = 12.3456f;
Debug.Log($"剩余时间：{time:F2}秒"); // 12.35

int current = 3;
int total = 10;
Debug.Log($"进度：{current}/{total}");

Debug.Log($"显示花括号：{{内容}} ");
```

- `{variable}`：插入变量；
- `{expression}`：可以执行简单表达式；
- `{value:F2}`：保留两位小数；
- `{{` 和 `}}`：输出真正的花括号；
- 插值最终会生成一个新字符串。不要在大量对象的每帧逻辑中无意义地反复拼接、更新UI或输出日志；是否需要优化以Profiler的 `GC.Alloc` 为准。

## 12. 高频面试题

1. 值类型与引用类型有什么区别？
2. class 与 struct 如何选择？
3. 接口与抽象类有什么区别？
4. 委托和 event 有什么区别？
5. Action 和 Func 有什么区别？
6. 什么是装箱和拆箱？
7. Lambda 为什么可能产生闭包？
8. Dictionary 与 List 的查找特点是什么？
9. async 是否一定开启新线程？
10. Unity 对象的 null 有什么特殊性？
11. C# event 是否等同于消息队列？
12. Unity 默认序列化字段还是属性？
13. C# 与 C++ 的类继承有什么主要区别？

## 面试回答模板

> Unity 开发中常用 C# 的面向对象、泛型集合、委托事件和异步能力。值类型赋值复制数据，引用类型赋值复制引用；接口适合表达可组合能力，抽象类适合共享状态和默认实现。事件用于模块通知，并应成对订阅和取消。性能方面需要关注装箱、闭包、字符串、LINQ 和临时集合带来的 GC，并通过 Profiler 验证，而不是只凭规则优化。
