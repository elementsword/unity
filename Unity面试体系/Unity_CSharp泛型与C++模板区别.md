# Unity C# 泛型与 C++ 模板区别

## 1. 核心结论

```text
C++ template：以编译期实例化和代码生成为核心
C# generic：以运行时类型系统和约束为核心
```

两者都能写 `Container<T>`、泛型函数和泛型容器，但能力边界与编译方式不同。

## 2. 编译模型不同

C++模板通常在使用具体类型时实例化：

```cpp
template<typename T>
T Max(T left, T right)
{
    return left > right ? left : right;
}

Max<int>(1, 2);
Max<float>(1.0f, 2.0f);
```

编译器根据 `int`、`float` 等具体类型生成对应实例，模板实现通常必须放在头文件或调用点可见的位置。

C#编译器会生成带泛型元数据的IL定义：

```csharp
public static T Max<T>(T left, T right)
{
    // 不能直接写left > right，除非约束提供可用操作。
    throw new NotImplementedException();
}
```

运行时仍然知道具体泛型类型：

```csharp
Type type = typeof(List<int>);
```

在普通CLR中，JIT会为泛型生成或共享机器码；引用类型实例通常可以共享代码，值类型通常需要更具体的机器码。Unity IL2CPP没有运行时JIT，会在构建时AOT生成代码，并使用泛型实例化与泛型共享规则。

## 3. C++偏向隐式能力，C#要求显式约束

C++模板可以直接使用T的操作，只要实际实例化类型支持即可：

```cpp
template<typename T>
T Add(T left, T right)
{
    return left + right;
}
```

如果T不支持 `+`，通常在实例化时产生编译错误。现代C++还可以使用Concepts明确约束。

C#泛型方法的实现会根据声明的约束进行类型检查，不能因为“以后传入的类型可能有这个成员”就直接调用：

```csharp
public static void PrintHealth<T>(T value)
{
    // Debug.Log(value.Health); // 编译错误：不知道T一定有Health。
}
```

需要接口或基类约束：

```csharp
public interface IHasHealth
{
    int Health { get; }
}

public static void PrintHealth<T>(T value)
    where T : IHasHealth
{
    Debug.Log(value.Health);
}
```

因此C#不使用传统模板式“只要表达式能编译就行”的隐式鸭子类型，而是通过接口、基类和泛型约束显式声明能力。

## 4. C#常用where约束

```csharp
where T : class       // 必须是引用类型
where T : struct      // 必须是非Nullable值类型
where T : BaseClass   // 必须继承指定基类
where T : IAbility    // 必须实现指定接口
where T : new()       // 必须具有公共无参构造函数
where T : unmanaged   // 必须是非托管类型
```

可以组合部分约束：

```csharp
public class Factory<T>
    where T : Component, IInitializable
{
}
```

创建 `new T()` 时必须声明 `new()` 约束：

```csharp
public static T Create<T>() where T : new()
{
    return new T();
}
```

## 5. C++模板能力更强的地方

C++支持而C#泛型通常没有直接对应能力的功能包括：

- 非类型模板参数；
- 模板参数包和可变参数模板；
- 类模板全特化和偏特化；
- SFINAE和Concepts；
- 模板元编程；
- 只要实际类型支持就直接使用运算符或成员。

C++非类型模板参数示例：

```cpp
template<typename T, std::size_t N>
struct FixedArray
{
    T values[N];
};
```

C#泛型尖括号只能传类型，不能直接写：

```csharp
// FixedArray<int, 10> // C#不支持把10作为泛型参数。
```

C#通常使用构造参数、常量、接口、重载或策略对象解决这些需求。

## 6. C#泛型没有C++式特化

C++可以针对特定类型提供模板特化实现：

```cpp
template<typename T>
struct Serializer;

template<>
struct Serializer<int>
{
    // int专用实现
};
```

C#不能为同一个泛型类型直接编写 `Serializer<int>` 的语言级特化。常见替代方案是：

- 方法重载；
- 接口和多态；
- 类型判断；
- Dictionary<Type, Strategy>注册策略；
- 独立的具体实现类。

## 7. 运算符差异

C++模板可以在实例化时检查 `+`、`>` 等运算符。

Unity 2022常用的C#/.NET配置中，仅写 `where T : struct` 并不能让下面代码通过：

```csharp
public static T Add<T>(T left, T right)
    where T : struct
{
    // return left + right; // 编译错误
}
```

因为 `struct` 约束不保证T一定定义加法。通常使用具体重载、接口封装、委托传入运算策略，或直接使用具体数值类型。

## 8. 协变与逆变

C#泛型接口和委托可以通过 `out`、`in` 声明协变与逆变。先假设：

```csharp
public class Animal { }
public class Dog : Animal { }
public class Cat : Animal { }
```

类型关系是：

```text
Dog → Animal
```

这里讨论的不是“Dog能否使用Animal的成员”，那是普通继承已经解决的问题。变体讨论的是多包了一层泛型以后，两个完整类型是否还能安全替换：

```text
普通继承问题：Dog 能不能当 Animal？                    可以
泛型变体问题：Generic<Dog> 能不能当 Generic<Animal>？  不一定
```

可以用三个直观例子理解：

```text
Dog工厂 → 可以当Animal工厂       生产者，协变
Animal医生 → 可以当Dog医生       消费者，逆变
Dog笼子 → 不能当Animal笼子       既能取又能放，所以不变
```

Dog工厂只会生产Dog，调用者把产品当Animal接收一定安全。Animal医生能治疗所有Animal，自然也能治疗Dog。Dog笼子如果被当成Animal笼子，别人就可能放入Cat，因此不安全。

### 协变后仍然保留虚方法多态

协变转换不会创建新的Animal对象，也不会把Dog对象切掉子类部分。集合中的对象运行时类型仍然是Dog：

```csharp
public class Animal
{
    public virtual void Speak()
    {
        Debug.Log("Animal");
    }
}

public class Dog : Animal
{
    public override void Speak()
    {
        Debug.Log("Dog");
    }
}
```

```csharp
IEnumerable<Dog> dogs = new List<Dog>
{
    new Dog()
};

IEnumerable<Animal> animals = dogs;

foreach (Animal animal in animals)
{
    animal.Speak(); // 输出Dog
}
```

变量和接口视角是Animal，但对象真实类型仍是Dog；virtual/override根据运行时真实类型派发。

如果父类方法不是virtual，或者子类使用 `new` 隐藏而不是 `override` 重写，则通过Animal引用调用时通常选择Animal版本：

```csharp
public class Animal
{
    public void Speak() { Debug.Log("Animal"); }
}

public class Dog : Animal
{
    public new void Speak() { Debug.Log("Dog"); }
}

Animal animal = new Dog();
animal.Speak(); // 输出Animal
```

这属于虚方法多态与方法隐藏的区别，不是协变导致的变化。

### 协变 `out`：方向相同

如果Dog可以当Animal使用，那么“生产Dog的对象”也可以当“生产Animal的对象”使用：

```csharp
IEnumerable<Dog> dogs = ...;
IEnumerable<Animal> animals = dogs;
```

方向保持一致：

```text
Dog                 → Animal
IEnumerable<Dog>    → IEnumerable<Animal>
```

原因是 `IEnumerable<out T>` 只从接口中产出T，读取Dog一定可以放进Animal变量：

```csharp
Animal animal = animals.First();
```

自定义协变接口：

```csharp
public interface IProducer<out T>
{
    T Get();
}
```

`out T`表示T主要出现在返回值位置，接口负责生产T。不能直接添加 `void Set(T value)`，否则调用者可能把Cat传给真正只接受Dog的生产者。

### 逆变 `in`：方向相反

一个能处理所有Animal的方法，当然也能处理Dog：

```csharp
Action<Animal> handleAnimal = animal =>
{
    Debug.Log(animal);
};

Action<Dog> handleDog = handleAnimal;
handleDog(new Dog());
```

这里继承方向与泛型赋值方向相反：

```text
Dog            → Animal
Action<Animal> → Action<Dog>
```

因为 `Action<in T>` 只消费传入的T。能吃下任意Animal的处理器，一定能吃下Dog。

自定义逆变接口：

```csharp
public interface IConsumer<in T>
{
    void Handle(T value);
}
```

`in T`表示T主要出现在方法输入参数位置，接口负责消费T。它不能直接声明 `T Get()`，因为一个能消费所有Animal的对象不保证能返回Dog。

### 不变：List为什么不能转换

`List<T>`既能读取T又能写入T，因此它是不变的：

```csharp
List<Dog> dogs = new List<Dog>();
// List<Animal> animals = dogs; // 编译错误
```

如果转换被允许，就可能执行：

```csharp
animals.Add(new Cat());
```

这样Cat会进入实际的Dog列表，所以编译器禁止转换。

### Func同时包含逆变和协变

`Func<TInput,TResult>`的定义思想是：

```csharp
Func<in TInput, out TResult>
```

- 输入参数使用 `in`，是逆变；
- 返回值使用 `out`，是协变。

例如“接收Animal并返回Dog”的函数，可以用在“接收Dog并返回Animal”的位置：

```csharp
Func<Animal, Dog> createDog = animal => new Dog();
Func<Dog, Animal> createAnimal = createDog;
```

调用者只会传Dog，而原函数能接收任何Animal；原函数返回Dog，而Dog也一定能作为Animal返回，因此两端都安全。

### 使用边界

- 泛型变体只能在接口和委托的类型参数声明中使用，普通泛型类不能直接声明 `class Box<out T>`；
- 变体转换主要适用于引用类型，`IEnumerable<int>`不能依靠协变转换成 `IEnumerable<object>`；
- C#数组还存在历史上的数组协变，但可能在运行时抛 `ArrayTypeMismatchException`，不要把它当作安全泛型变体使用；
- `out`和 `in` 在这里是泛型变体标记，不是方法参数中的 `out/ref/in` 传参语义。

### 实际使用频率

协变和逆变属于“底层经常使用、业务代码很少主动声明”的知识：

- `IEnumerable<out T>`、`IReadOnlyCollection<out T>`、`IReadOnlyList<out T>` 的只读输出经常触发协变；
- `Action<in T>`、`IComparer<in T>`、`IEqualityComparer<in T>` 等消费者经常使用逆变；
- `Func<in T,out TResult>` 同时使用输入逆变和输出协变；
- 普通Unity业务代码通常直接使用这些系统接口和委托，不必频繁自定义 `IProducer<out T>` 或 `IConsumer<in T>`；
- 框架、公共API、事件系统和通用工具库设计时，自定义变体的价值更高。

面试和代码阅读应能解释IEnumerable为什么能协变、List为什么不变、Action为什么逆变；但不需要为了使用out/in强行设计复杂接口。

记忆方式：

```text
out：只往外给，生产者，协变，方向相同
in ：只往里收，消费者，逆变，方向相反
既读又写：通常不变
```

C++模板类型之间默认也不存在类似继承转换，但它没有C#这种统一的泛型接口协变/逆变声明机制。

## 9. 与HybridCLR的关系

Mono/JIT环境可以在运行时为新泛型实例生成机器码；IL2CPP是AOT，构建Player时必须提前生成所需代码，并通过泛型共享减少代码膨胀。

当热更新程序集使用基础包未覆盖的AOT泛型代码时，需要关注：

- 对应泛型实例是否已经生成；
- AOT程序集元数据是否完整；
- HybridCLR补充元数据与泛型解释执行能力；
- 热更新DLL与基础包AOT程序集版本是否匹配。

初学阶段先理解“C#泛型在运行时有类型信息，IL2CPP需要AOT考虑泛型实例”即可，不必立即研究所有泛型共享细节。

## 10. 快速对照

| C++模板 | C#泛型 |
|---|---|
| 编译期实例化为核心 | IL泛型元数据与运行时类型系统为核心 |
| 可隐式使用T支持的表达式 | 必须由约束证明成员可用 |
| 支持特化、非类型参数、参数包 | 通常不支持这些模板元编程能力 |
| Concepts/SFINAE描述要求 | `where T : ...`描述约束 |
| 实现通常需要在实例化处可见 | 泛型实现正常编译进程序集 |
| 没有C#式统一协变/逆变声明 | 接口和委托支持 `out/in` 变体 |

## 11. 面试简答

> C++模板和C#泛型都能实现类型复用，但机制不同。C++模板以编译期实例化和代码生成为核心，支持特化、非类型参数、参数包和模板元编程，也允许先使用T的表达式再在实例化时检查。C#泛型是运行时类型系统的一部分，IL中保留泛型元数据，泛型实现必须通过where约束明确可用成员，不支持C++式模板特化和非类型参数。在Unity的IL2CPP AOT环境中还需要关注泛型实例化、泛型共享和补充元数据。
