# Unity C# 值类型、引用类型与装箱

## 1. 最核心区别：赋值复制什么

值类型变量保存数据本身，赋值时复制一份数据：

```csharp
int first = 10;
int second = first;

second = 20;

Debug.Log(first);  // 10
Debug.Log(second); // 20
```

常见值类型：

- `int`、`float`、`bool`；
- `enum`；
- 所有 `struct`；
- Unity的 `Vector2`、`Vector3`、`Quaternion`、`Color`、`Ray`、`RaycastHit`。

引用类型变量保存对象引用，赋值时复制引用，两个变量可以指向同一对象：

```csharp
public class PlayerData
{
    public int Health;
}

PlayerData first = new PlayerData();
first.Health = 100;

PlayerData second = first;
second.Health = 20;

Debug.Log(first.Health); // 20
```

常见引用类型：

- `class`；
- 数组；
- `string`；
- 委托；
- 接口变量保存的引用类型对象；
- `GameObject`、`Component`、`MonoBehaviour`、`ScriptableObject`等Unity对象。

更准确的C#类型分类是：class类型、interface类型、数组类型和delegate类型都属于引用类型。`string`是 `System.String` 这个密封class的别名，因此也是引用类型；数组即使保存int，数组对象本身仍是引用类型：

```csharp
int[] first = { 1, 2, 3 };
int[] second = first;
second[0] = 100;

Debug.Log(first[0]); // 100
```

引用可以帮助理解成“类似地址的对象引用”，但它不是C++中可直接进行指针运算的裸内存地址。托管GC可能移动对象，C#普通代码通过受运行时管理的引用访问对象。

复制引用不等于之后对变量做任何操作都会修改原对象。修改对象成员会影响共享对象，但重新给变量赋值只会改变该变量保存的引用：

```csharp
PlayerData first = new PlayerData();
PlayerData second = first;

second = new PlayerData();
// first仍指向原来的对象。
```

`string`虽然是引用类型，但不可变；字符串“修改”会创建或取得另一个字符串，再让变量指向新对象，因此常表现得像值类型。

## 2. class与struct

```csharp
public class Enemy
{
    public int Health;
}

public struct DamageInfo
{
    public int Amount;
    public Vector3 Position;
}
```

| class | struct |
|---|---|
| 引用类型 | 值类型 |
| 赋值复制引用 | 赋值复制全部字段数据 |
| 可以继承另一个类 | 不能继承类或其他struct |
| 可以为null | 默认不可为null，可使用 `T?` |
| 适合有身份、生命周期和共享状态的对象 | 适合较小、相对独立的数据组合 |

不要因为struct可能减少对象分配，就把所有类型都改成struct。较大的struct频繁赋值、传参和集合访问会产生复制成本，可变struct也容易产生“改的是副本”问题。

## 3. Unity中最常见的struct副本问题

`Transform.position` 的类型是 `Vector3`，Vector3是struct。读取属性时得到一个值副本：

```csharp
Vector3 position = transform.position;
position.x = 10f;

// 必须把修改后的副本设置回去。
transform.position = position;
```

不能把“修改局部Vector3”理解成已经修改Transform内部状态。

List中的struct也会发生类似问题：

```csharp
public struct ItemState
{
    public int Count;
}

List<ItemState> items = new List<ItemState>();
ItemState state = items[0]; // 取出副本
state.Count++;
items[0] = state;           // 写回集合
```

## 4. struct内部也可以保存引用

struct复制的是每个字段。如果字段本身是引用类型，复制的是那个引用：

```csharp
public struct TeamInfo
{
    public List<string> Members;
}
```

```csharp
TeamInfo first = new TeamInfo
{
    Members = new List<string>()
};

TeamInfo second = first;
second.Members.Add("Player");

Debug.Log(first.Members.Count); // 1
```

两个TeamInfo是两个struct副本，但其中的Members字段仍指向同一个List。这是浅复制，不是递归复制整个对象图。

## 5. 方法参数默认也是按值传递

C#方法参数默认复制变量中的内容。

值类型参数复制数据：

```csharp
void Change(int value)
{
    value = 100;
}
```

调用后外部int不变。

引用类型参数复制引用：

```csharp
void Damage(PlayerData player)
{
    player.Health = 0; // 修改同一个对象
}
```

但是在方法内部重新赋值引用，不会改变调用者变量：

```csharp
void Replace(PlayerData player)
{
    player = new PlayerData();
}
```

因为方法只替换了自己的引用副本。若需要方法直接替换调用者变量，需要使用 `ref` 或 `out`。

## 6. string为什么看起来像值类型

`string`是引用类型，但它不可变：

```csharp
string first = "Hello";
string second = first;
second = "World";
```

给second重新赋值不会修改原字符串对象，只是让second指向另一个字符串，所以first仍然是Hello。这种表现像值类型，但string本质仍是引用类型。

字符串拼接通常会产生新字符串对象，高频拼接需要关注GC分配。

## 7. 栈与堆的常见误区

不能简单背成“值类型一定在栈，引用类型一定在堆”。

- 局部值类型可能位于栈、寄存器或被编译器优化；
- class对象的值类型字段会作为对象的一部分存放在托管堆对象中；
- 值类型数组中的元素通常直接连续存放在数组对象内部；
- 被装箱的值类型会产生托管堆对象；
- 捕获进闭包的局部变量可能被提升到闭包对象中。

面试中更可靠的表述是：值类型语义是复制数据，引用类型语义是复制引用；具体物理存放位置由上下文、运行时和编译器决定。

## 8. 装箱与拆箱

装箱是把值类型包装成引用类型对象：

```csharp
int value = 10;
object boxed = value; // 装箱
```

拆箱是取回原值类型：

```csharp
int result = (int)boxed; // 拆箱
```

装箱时复制的是当时的值，之后修改原变量不会改变箱中数据：

```csharp
int value = 10;
object boxed = value;

value = 20;

Debug.Log(boxed); // 仍然是10
```

普通拆箱会再复制出一个值，修改拆箱副本也不会改变盒内数据：

```csharp
object boxed = 10;

int copy = (int)boxed;
copy = 20;

Debug.Log(boxed); // 仍然是10
```

若要更新通常是重新装箱，并让变量引用新的盒子：

```csharp
copy = 20;
boxed = copy;

Debug.Log(boxed); // 20
```

这里不是把原装箱对象中的10原地改成20，而是通常创建新的装箱结果，再把boxed引用改为指向它。

自定义可变struct存在高级例外：如果它实现接口并通过指向同一盒子的接口引用调用修改实例状态的方法，可以修改盒内那份struct。反射和unsafe也可能做到。但这种行为容易混淆，应优先使用不可变struct或“拆箱、修改、重新装箱”的清晰流程；对于int等基础值类型，正常代码直接替换装箱值即可。

拆箱必须先还原为装箱时的准确值类型，不能只看数值上是否可以转换：

```csharp
short value = 10;
object boxed = value;

// int wrong = (int)boxed; // InvalidCastException
short correct = (short)boxed;
int converted = correct;
```

因为箱中保存的是 `System.Int16`，不是 `System.Int32`。

### struct转换为接口也可能装箱

```csharp
public interface IDamage
{
    int GetAmount();
}

public struct DamageInfo : IDamage
{
    public int Amount;

    public int GetAmount()
    {
        return Amount;
    }
}
```

```csharp
DamageInfo damage = new DamageInfo { Amount = 10 };
IDamage interfaceValue = damage; // 通常发生装箱
```

因为接口变量需要以引用形式持有这个struct值。泛型约束可以让运行时在许多情况下使用受约束调用，避免为了调用接口而先转换成接口变量：

```csharp
public static int ReadDamage<T>(T value)
    where T : struct, IDamage
{
    return value.GetAmount();
}
```

是否实际分配仍应以当前Unity版本、后端和Profiler结果为准。

### 常见隐式装箱位置

- 把int、enum或struct传给 `object` 参数；
- 存入 `object[]`；
- 使用旧的非泛型集合如ArrayList、Hashtable；
- 把struct赋值给它实现的接口变量；
- 某些格式化、日志和反射API；
- 某些通过非泛型接口枚举值类型集合的代码路径。

装箱通常需要创建托管对象并复制数据，可能产生GC.Alloc。高频代码中应避免不必要装箱。

泛型集合可以避免把值类型统一转成object：

```csharp
List<int> values = new List<int>();
values.Add(10);
```

某些接口调用、非泛型容器、字符串格式化和把struct传给object参数时可能发生装箱，应通过Profiler确认真实分配。

拆箱本身主要进行类型检查并取回值，一般不是新的装箱分配；真正造成托管堆对象和后续GC压力的是装箱。偶尔一次装箱通常无关紧要，重点避免Update、物理循环和大量UI刷新中的重复装箱。

### 装箱为什么可能造成卡顿

`int`作为局部值使用时，不需要为每一个数值单独创建托管对象；当它被转换成object时，运行时需要准备一个带对象头和类型信息的托管对象，并把int值复制进去。这个盒子的内存占用通常不只是int本身的4字节。

```csharp
private void HandleValue(object value)
{
    // 使用value。
}

private void Update()
{
    HandleValue(score); // score是int，传给object时装箱。
}
```

单次流程：

```text
score的int值
    ↓ 装箱
创建托管对象并复制数值
    ↓
HandleValue使用对象
    ↓
没有引用后成为待回收垃圾
```

GC不会每产生一个盒子就立即回收，而是先让这些不可达对象累积，之后扫描并回收托管堆。分配和回收都需要CPU时间；垃圾很多时，某一帧可能承担较多GC工作，表现为帧耗时增加或卡顿。增量GC可以把部分工作拆到多帧，但不能消除分配总量。

例如每帧遍历1000个单位，把每个int生命值装箱一次：

```csharp
foreach (Unit unit in units)
{
    HandleValue(unit.Health);
}
```

60 FPS时理论上会产生约：

```text
1000 × 60 = 60000次装箱/秒
```

一次装箱通常很小，六万次连续分配与后续回收才可能成为问题。因此装箱不是内存泄漏，临时盒子最终可以回收；问题是它们形成不必要的分配吞吐和GC工作。

常见减少方式：

- 使用 `List<int>` 而不是保存object的非泛型容器；
- 回调需要int时使用 `Action<int>`，不要为了通用而统一使用 `Action<object>`；
- 使用泛型方法保留具体值类型，而不是把所有参数接成object；
- 避免在Update、大循环和频繁UI刷新中进行不必要的object转换、格式化和日志；
- 用Unity Profiler确认 `GC.Alloc` 的来源和频率，再决定是否优化。

## 9. Nullable值类型

普通值类型不能为null：

```csharp
// int value = null; // 错误
```

使用 `Nullable<T>` 或 `T?`：

```csharp
int? score = null;

if (score.HasValue)
{
    Debug.Log(score.Value);
}
```

`int?` 是 `Nullable<int>` 的简写。

## 10. 装箱是否是C#独有

装箱概念不是C#独有。C#中的装箱主要来自.NET/CLR统一类型系统，其他.NET语言如F#、VB.NET也会遇到值类型转换为object或接口时的装箱。C#编译到IL时可以出现 `box`、`unbox`/`unbox.any` 等语义。

Java也有类似的装箱，但它把基本类型与包装类配对：

```text
int     ↔ Integer
double  ↔ Double
boolean ↔ Boolean
```

Java的自动装箱通常是基本类型与包装类之间的转换，和.NET中所有struct统一属于值类型、可以装箱到object/接口的模型并不完全相同。

C++没有GC托管统一对象系统中的同类自动装箱。它可以通过 `std::any`、`std::variant`、模板类型擦除或自定义包装对象实现类似“把值放入通用容器”的效果，但机制、生命周期和分配规则不同，不能直接等同于CLR boxing。

Unity使用Mono时按.NET运行时执行这些语义；使用IL2CPP时虽然C# IL被提前转换成C++，C#可观察到的装箱语义仍需保留，相关托管对象分配与GC压力不会因为最终生成C++就自动消失。

## 11. 选择class还是struct

优先class的情况：

- 对象有明确身份和共享状态；
- 多处需要观察同一个对象的变化；
- 需要继承与多态；
- 生命周期较复杂；
- 对象较大或经常传递。

考虑struct的情况：

- 表达一个相对较小的值；
- 复制后应当成为独立数据；
- 适合作为数学量、坐标、颜色、结果数据；
- 最好保持不可变或修改行为清晰。

## 12. 面试简答

> 值类型赋值复制数据，引用类型赋值复制引用。struct是值类型，class是引用类型，但值类型不一定物理存储在栈上，具体位置取决于上下文。方法参数默认按值传递，因此引用类型参数复制的是引用，可以修改同一个对象，但重新赋值参数不会替换调用者变量。值类型转换为object或接口引用时可能发生装箱并产生托管分配。Unity中Vector3等是struct，读取属性或List元素时要注意拿到的是副本。
