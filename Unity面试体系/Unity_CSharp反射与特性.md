# Unity C# 反射与特性

> 一句话：反射是运行时“按名字”查类型、读成员、调方法；特性是贴在代码上的元数据，本身不会执行，要靠反射读出来。

反射补的是这一环：编译期不知道具体类型，运行时才决定要创建谁、调用谁。Unity 里 HybridCLR 热更新入口、编辑器批量工具、JSON 反序列化、依赖注入都依赖它；但它同时是 IL2CPP 裁剪和 AOT 限制的重灾区。

## 1. 反射解决什么问题

正常 C# 调用在编译期就确定了类型：

```csharp
Player player = new Player();
player.TakeDamage(10);
```

反射把“确定”推迟到运行时：

```csharp
Type type = Type.GetType("Game.Player, Assembly-CSharp");
object player = Activator.CreateInstance(type);
MethodInfo method = type.GetMethod("TakeDamage", new[] { typeof(int) });
method.Invoke(player, new object[] { 10 });
```

它带来三种能力：

| 能力 | 典型场景 |
|---|---|
| 按字符串找类型 | 配置表写 `"FireBall"`，运行时实例化对应技能类 |
| 按名字找成员 | 编辑器工具批量改字段、测试读取私有状态 |
| 读取元数据 | 读 `[SerializeField]`、`[Guid]`、`[Test]` 等特性做自动化 |

代价也很明确：

- 编译器帮不上忙，拼错名字只能运行时发现；
- 参数和返回值走 `object`，值类型会装箱；
- 链接器（Unity linker / IL2CPP）看不到调用关系，可能把目标代码裁掉；
- IL2CPP 不能 `Reflection.Emit`，泛型实例也可能没有提前生成。

所以判断标准是：**能静态确定的调用不要用反射；必须运行时决定的，只做一次并缓存结果。**

## 2. 核心类型与入口

`System.Reflection` 里最常打交道的是这些：

| 类型 | 代表什么 | 常用成员 |
|---|---|---|
| `Assembly` | 一个已加载的程序集（`.dll`/`.exe`） | `GetType`、`GetTypes`、`GetName`、`GetManifestResourceStream` |
| `Type` | 一个类型（类、结构体、接口、枚举、委托） | `GetMethod`、`GetField`、`GetProperty`、`GetConstructor`、`IsAssignableFrom` |
| `MethodInfo` | 方法 | `Invoke`、`GetParameters`、`MakeGenericMethod`、`IsStatic` |
| `PropertyInfo` | 属性 | `GetValue`、`SetValue`、`CanRead`、`CanWrite` |
| `FieldInfo` | 字段 | `GetValue`、`SetValue`、`IsPrivate` |
| `ConstructorInfo` | 构造函数 | `Invoke` |
| `EventInfo` | 事件 | `AddEventHandler`、`RemoveEventHandler` |
| `Attribute` | 元数据标记 | `GetCustomAttribute`、`GetCustomAttributes` |
| `Activator` | 创建实例的快捷入口 | `CreateInstance` |
| `BindingFlags` | 搜索规则 | `Public`、`NonPublic`、`Static`、`Instance`、`DeclaredOnly` |

取得 `Type` 的四种常见方式：

```csharp
Type a = typeof(Player);                 // 编译期已知类型，最安全
Type b = someObject.GetType();           // 运行时真实类型（虚方法/派生类也准确）
Type c = Type.GetType("Game.Player, Assembly-CSharp"); // 需要程序集限定名
Type d = typeof(Player).Assembly.GetType("Game.Player"); // 已知程序集时更稳
```

几个容易踩的点：

- `Type.GetType("Game.Player")` 只会在“当前程序集”和 `mscorlib` 里找，业务类型通常要写 `"命名空间.类型, 程序集名"`；
- `obj.GetType()` 返回运行时类型，不受变量声明类型影响；`typeof(T)` 是编译期类型，泛型方法里 `typeof(T)` 可能是基类；
- `GetType()` 不能被重写（`object.GetType` 不是虚方法），不要试图通过重写它来伪装类型。

`BindingFlags` 的默认值是 `Public | Instance | Static`，**不含 `NonPublic`**：

```csharp
// 找不到私有方法，返回 null
MethodInfo wrong = type.GetMethod("Refresh");

// 正确：私有实例方法
MethodInfo right = type.GetMethod("Refresh",
    BindingFlags.Instance | BindingFlags.NonPublic);

// 只看自己声明的成员，不找父类
MethodInfo own = type.GetMethod("Refresh",
    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
```

## 3. 最小可运行：找到并调用

先给一个完整的最小示例。假设有这样一个类：

```csharp
namespace Game
{
    public class Player
    {
        private int _hp = 100;

        public void TakeDamage(int damage)
        {
            _hp -= damage;
            Debug.Log($"HP = {_hp}");
        }

        private string GetState() => _hp > 0 ? "Alive" : "Dead";
    }
}
```

反射调用公共方法：

```csharp
Type type = typeof(Player);
object instance = Activator.CreateInstance(type);

MethodInfo method = type.GetMethod("TakeDamage", new[] { typeof(int) });
method.Invoke(instance, new object[] { 10 });   // 参数装箱进 object[]
```

调用私有方法只是换标志位：

```csharp
MethodInfo state = type.GetMethod("GetState",
    BindingFlags.Instance | BindingFlags.NonPublic);

object result = state.Invoke(instance, null);   // 无参传 null
Debug.Log(result);                              // string，需强转才能用具体类型
```

几个必须记住的细节：

- `Invoke` 的第二个参数是 `object[]`，`int`/`float`/`bool` 会被装箱，一次调用至少一次分配；
- 静态方法的目标对象传 `null`：`method.Invoke(null, args)`；
- 目标对象类型不匹配会抛 `TargetException`，参数个数/类型不匹配抛 `ArgumentException`；
- `GetMethod` 找不到返回 `null`，紧接着 `Invoke` 会 `NullReferenceException`，所以要显式判空；
- 同名重载不指定参数类型时，`GetMethod("Foo")` 会抛 `AmbiguousMatchException`，应传入 `new[] { typeof(int) }` 这样的参数类型列表；
- 返回值是 `object`，值类型要拆箱回准确类型：`int hp = (int)field.GetValue(instance);`。

## 4. 字段、属性与构造函数

字段：

```csharp
FieldInfo hpField = type.GetField("_hp",
    BindingFlags.Instance | BindingFlags.NonPublic);

int hp = (int)hpField.GetValue(instance);
hpField.SetValue(instance, 50);
```

属性：

```csharp
PropertyInfo hpProp = type.GetProperty("Hp");
object value = hpProp.GetValue(instance);   // 内部调用 get 访问器
hpProp.SetValue(instance, 80);              // 内部调用 set 访问器
```

属性不是字段，`GetProperty("Hp")` 找不到时不要误以为是 `SetValue` 写错；自动属性的真实字段是 `<Hp>k__BackingField`，通常不需要直接碰。

索引器属性名叫 `Item`：

```csharp
PropertyInfo indexer = type.GetProperty("Item");
object v = indexer.GetValue(instance, new object[] { 0 });
```

构造函数分两种写法：

```csharp
// 无参构造
object a = Activator.CreateInstance(type);

// 带参构造
object b = Activator.CreateInstance(type, new object[] { 100, "Bob" });

// 指定构造并显式拿到 ConstructorInfo
ConstructorInfo ctor = type.GetConstructor(new[] { typeof(int) });
object c = ctor.Invoke(new object[] { 100 });
```

`Activator.CreateInstance` 内部也是找构造函数再调用，只是少写几行；对泛型类型要先 `MakeGenericType` 再创建。

结构体有一个与装箱相关的坑：`FieldInfo.SetValue`/`PropertyInfo.SetValue` 作用在**装箱后的副本**上。

```csharp
object boxed = new Vector3Int(1, 2, 3);
typeof(Vector3Int).GetField("x").SetValue(boxed, 5);  // 改的是盒子里的值
Vector3Int v = (Vector3Int)boxed;                      // v.x == 5

Vector3Int original = new Vector3Int(1, 2, 3);
typeof(Vector3Int).GetField("x").SetValue(original, 5); // 改的是装箱副本
// original.x 仍然是 1，必须写回：original = (Vector3Int)boxed;
```

这一点和《Unity C# 值类型、引用类型与装箱》里的“装箱后与原变量独立”是同一件事。

## 5. 特性 Attribute：定义、读取与内置项

特性是编译进元数据的标记，不会被自动执行：

```csharp
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method,
    AllowMultiple = false, Inherited = true)]
public class GuidAttribute : Attribute
{
    public string Id { get; }

    public GuidAttribute(string id)
    {
        Id = id;
    }
}
```

使用与读取：

```csharp
[Guid("player")]
public class Player { }

Type type = typeof(Player);
GuidAttribute guid = type.GetCustomAttribute<GuidAttribute>();
if (guid != null)
    Debug.Log(guid.Id);

// 判断是否存在，比取出来判空更轻
bool has = type.IsDefined(typeof(GuidAttribute), inherit: false);

// 取多个（AllowMultiple = true 时）
object[] all = type.GetCustomAttributes(typeof(GuidAttribute), false);
```

`AttributeUsage` 的三个参数要能解释：

- `AttributeTargets`：能贴在类、方法、字段、参数还是程序集上；
- `AllowMultiple`：同一处能否重复贴；
- `Inherited`：派生类调用 `GetCustomAttribute` 时是否能看到基类的特性。

自定义特性只能保存有限类型的数据：基本值类型、`string`、`Type`、枚举、这些类型的一维数组。不能放委托、任意对象实例或泛型集合。

Unity 里常见的内置特性，面试经常混问，要分清“谁在读它”：

| 特性 | 读取者 | 作用 |
|---|---|---|
| `[SerializeField]` | Unity 序列化器 | 让私有字段显示并参与序列化 |
| `[Range(0, 10)]` | Inspector | 只限制滑条范围，运行时代码赋值不受限 |
| `[Header("…")]` / `[Tooltip("…")]` | Inspector | 分组标题 / 悬停说明 |
| `[RequireComponent(typeof(Rigidbody))]` | Unity 编辑器 | 挂脚本时自动补组件，运行时不强制 |
| `[ExecuteInEditMode]` | Unity 编辑器 | 非运行状态也执行生命周期 |
| `[ContextMenu("…")]` | Unity 编辑器 | 组件右键菜单项 |
| `[MenuItem("Tools/…")]` | Unity 编辑器 | 顶部菜单项，要求静态方法 |
| `[CreateAssetMenu]` | Unity 编辑器 | 右键创建 ScriptableObject 资产 |
| `[Serializable]` | Unity 序列化器 / .NET | 让自定义类可序列化（Unity 里对 class 才必要） |
| `[NonSerialized]` | 序列化器 | 排除字段 |
| `[Obsolete("…")]` | 编译器 | 编译期警告/错误 |
| `[Conditional("DEBUG")]` | 编译器 | 条件编译方法调用 |
| `[Flags]` | `Enum.ToString` | 枚举按位组合显示 |
| `[Preserve]` | Unity linker | 防止裁剪，AOT 下必须知道 |

关键区分：**`[Range]`、`[Header]` 这类特性是编辑器/序列化器在读，运行时改字段不会触发任何校验。** 面试问“特性会不会在运行时执行”，答案是不会，它只是数据，行为来自读取它的那套代码。

## 6. 反射在 Unity 项目的真实用途

按出现频率排：

1. **热更新入口**：HybridCLR 从 `StreamingAssets` 读 `HotUpdate.dll.bytes`，`Assembly.Load(byte[])` 后按类型名找入口方法并 `Invoke`；
2. **编辑器工具**：批量检查 Prefab、按命名规则补组件、生成配置表、`AssetPostprocessor` 改导入设置；
3. **序列化**：Newtonsoft.Json 这类库靠反射读写字段/属性，Unity 自带的 `JsonUtility` 反而不是反射实现；
4. **依赖注入 / 事件总线**：按 `Type` 做注册表和 `Activator.CreateInstance`；
5. **测试框架**：NUnit 反射查找 `[Test]` 方法并调用；
6. **插件兼容**：运行时探测某个内部 API 是否存在，避免版本差异直接崩（下面第 11 节有真实案例）。

这些场景的共同点是“启动阶段做一次、结果缓存”，而不是每帧反射。

## 7. IL2CPP / AOT 下的限制（重点）

这是反射类问题最容易翻车的地方。Mono 编辑器里能跑，不代表 IL2CPP 真机包能跑。

### 7.1 不能运行时生成代码

`Reflection.Emit`、`AssemblyBuilder` 在 IL2CPP 下不可用，`TypeBuilder` 直接报错。Unity 里需要“运行时生成逻辑”只能走代码生成（构建前）、解释执行（HybridCLR）或数据驱动。

### 7.2 泛型实例必须提前生成

IL2CPP 是 AOT：每个 `List<MyStruct>` 这样的泛型实例都要在构建时生成对应 C++ 代码。

```csharp
MethodInfo open = typeof(Wrapper).GetMethod("Create");
MethodInfo closed = open.MakeGenericMethod(typeof(MyStruct)); // 可能失败
```

如果 `MakeGenericMethod` 用到的类型组合在工程里没有任何静态引用，AOT 编译器就不会为它生成代码，运行时报 `ExecutionEngineException` 或“找不到方法”。解决方式是显式静态引用一次，或借助 HybridCLR 的补充元数据（解释执行热更新程序集里的泛型）。

引用类型共享泛型实例的情况会好一些，值类型泛型实例最容易出问题。

### 7.3 裁剪会删掉“只被反射使用”的代码

Unity linker 做静态可达性分析，反射调用不在图里：

```csharp
MethodInfo m = type.GetMethod("OnCheatCommand"); // 没有任何静态调用
m.Invoke(null, null);                            // 真机上 m 可能为 null
```

三种保留手段：

```csharp
// 1. 特性标注（最省事）
[Preserve]
private static void OnCheatCommand() { }

// 2. link.xml（可精确到成员）
// <linker>
//   <assembly fullname="Assembly-CSharp">
//     <type fullname="Game.Player" preserve="all" />
//   </assembly>
// </linker>

// 3. 降低裁剪级别（Managed Stripping Level 设为 Minimal/Disabled，代价是包体）
```

补充事实：Mono 后端的 Managed Stripping Level 默认 `Disabled`，IL2CPP 默认 `Minimal`；级别越高删得越多，`High` 明确要求仔细使用 `[Preserve]` 与 `link.xml`。`[Preserve]` 标在类型上会连默认构造函数一起保留，只保留其中一个时要用 `link.xml`。

另外还有 `[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]`，用于“没有被任何程序集引用、但必须参与链接分析”的插件程序集（例如只靠 `[RuntimeInitializeOnLoadMethod]` 启动的包）。

### 7.4 `Assembly.Load` 的开销差异

- Mono（编辑器/桌面）：有完整反射，`Assembly.LoadFrom`、`Assembly.Load(byte[])` 都可用；
- IL2CPP：没有 JIT，`Assembly.Load(byte[])` 默认不可用，动态加载程序集必须靠 HybridCLR 这类解释器方案；
- 所以在 Editor 里“从 AppDomain 找已加载程序集”与在 Player 里“读 DLL 字节再 Load”是两条不同代码路径。

### 7.5 字符串查找也受裁剪影响

`Type.GetType("Game.SomeType")`、`GetMethod("Name")` 都依赖元数据存在。裁剪后类型被删，查找返回 `null`，不是抛异常，所以线上表现为“功能静默失效”。日志里要打清楚“没找到哪个类型/方法”，否则很难定位。

## 8. 性能：反射慢在哪，怎么优化

慢在三处：

1. 按字符串查找：每次 `GetMethod("X")` 都要做名称比较，还可能分配参数数组；
2. 参数装箱：`object[]` 里装值类型，每次调用都分配；
3. 调用本身：`Invoke` 走运行时检查（签名、可见性、类型转换），比直接调用慢一到两个数量级。

优化顺序：

```csharp
// 第一层：缓存 MemberInfo，避免重复查找
private static readonly Dictionary<(Type, string), MethodInfo> Cache
    = new Dictionary<(Type, string), MethodInfo>();

static MethodInfo GetCached(Type type, string name)
{
    var key = (type, name);
    if (!Cache.TryGetValue(key, out MethodInfo method))
    {
        method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public);
        Cache[key] = method;
    }
    return method;
}
```

```csharp
// 第二层：缓存强类型委托，绕开 Invoke 的装箱和检查
MethodInfo method = typeof(Player).GetMethod("TakeDamage");
var takeDamage = (Action<int>)Delegate.CreateDelegate(
    typeof(Action<int>), playerInstance, method);

takeDamage(10);   // 之后就是普通委托调用
```

委托绑定的前提是签名完全匹配；重载多、签名不固定时，可以退回 `Invoke` 并接受开销，或者用表达式树/IL 生成（IL2CPP 下受限，Mono 可用）。

实践原则：

- 启动时扫描一次程序集，建立“名称 → 类型/委托”的注册表；
- 运行期只查表，不查反射；
- 必须每帧调用时，先量化：Profiler 里反射调用通常显示为 `System.Reflection.MethodInfo.Invoke`，配合 `GC.Alloc` 看装箱；用 Deep Profile 才能看到具体方法名，开销大、只在定位时开。

## 9. 常见错误清单

- 只写 `GetMethod("Private")` 就以为能拿到私有方法 → 缺 `BindingFlags.NonPublic`；
- 同名重载不传参数类型 → `AmbiguousMatchException`；
- `GetMethod` 返回 `null` 直接 `Invoke` → `NullReferenceException`，定位困难；
- 静态方法传了实例对象、实例方法传了 `null` → `TargetException`；
- `int` 参数写成 `10`（不是 `object`）→ 编译不过或类型不匹配，必须 `new object[] { 10 }`；
- 结构体 `SetValue` 不写回 → 原变量没变；
- 编辑器能跑、打包后 `GetMethod` 返回 `null` → 忘记 `[Preserve]`/`link.xml`；
- 用 `Assembly.LoadFrom` 加载热更新 DLL → IL2CPP 下不可用，应走 HybridCLR/AOT 元数据方案；
- 每帧 `GetMethod` 或每帧 `Invoke` → 热点，先缓存再说；
- 用反射替代接口/委托做业务解耦 → 可维护性下降，属于“为了用反射而用反射”。

## 10. 高频面试问答

### 反射是什么？能做什么？

> 反射是运行时读取程序集元数据并据此操作的能力：可以按名字找类型、创建实例、读写字段属性、调用方法、读取特性。它解决“编译期不知道具体类型”的问题，典型用途是插件加载、编辑器工具、序列化、依赖注入和热更新入口。

### `typeof(T)`、`obj.GetType()`、`Type.GetType(string)` 有什么区别？

> `typeof` 是编译期类型，泛型里得到的是 `T` 的声明类型；`GetType()` 返回对象运行时真实类型，不能被重写；`Type.GetType(string)` 按名字查找，业务类型需要程序集限定名，且受裁剪影响。

### 反射调用为什么慢？怎么优化？

> 三个原因：字符串查找、参数装箱、`Invoke` 的运行时检查。优化是缓存 `MethodInfo`，进一步用 `Delegate.CreateDelegate` 或表达式树转成强类型委托，把反射限制在初始化阶段。

### IL2CPP 下反射有什么限制？

> 不能 `Reflection.Emit`；泛型实例必须 AOT 提前生成，`MakeGenericType`/`MakeGenericMethod` 用到未生成的组合会失败；只被反射引用的代码会被裁剪，需要 `[Preserve]` 或 `link.xml` 保留；`Assembly.Load(byte[])` 默认不可用，动态程序集要靠 HybridCLR。

### 特性会执行吗？

> 不会。特性只是写进元数据的标记，行为来自读取它的代码：`[Range]` 由 Inspector 读，`[Preserve]` 由 linker 读，`[Obsolete]` 由编译器读。运行时改字段不会触发特性校验。

### 怎么读取私有字段/方法？有什么风险？

> 字段用 `GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)`，方法同理。风险是强耦合内部实现、重命名即失效、裁剪后找不到，一般只用于编辑器工具和测试。

### 反射和序列化是什么关系？

> Unity 自带的序列化器不走 `System.Reflection`，它有自己的规则（字段可见性、`[SerializeField]`、不支持字典等）；Newtonsoft.Json 这类第三方库则用反射读写成员。面试要能说清“哪套序列化在读什么”。

### 怎么让只被反射调用的代码不被裁掉？

> 三种手段：`[Preserve]` 精确标注、`link.xml` 按程序集/类型/成员保留、降低 Managed Stripping Level。生产环境优先前两种，第三种只作为兜底。

### 反射能不能替代接口和事件？

> 不能。反射适合“运行时才知道类型”的边界（插件、热更新、编辑器），业务内部用接口、委托和事件更安全、更快、可静态检查。反射是最后的适配手段，不是架构手段。

### 反射在项目里实际用在哪？

> 说真实场景：热更新入口按类型名调用、编辑器批量检查 Prefab、配置表反序列化、插件版本兼容探测。重点不是 API，而是“为什么这里必须运行时决定”。

## 11. 结合项目：HybridCLR 与反射调用

学习记录里有一个真实案例，非常适合当面试素材：

> Chaos Kitchen 在 Unity 2022.1 上安装 HybridCLR 8.14.1 后报 `MethodHook: targetMethod ... can not be null`。原因是插件通过反射找 `UnityEditorInternal.IL2CPPUtils.GetIl2CppFolder(out bool)`，而 2022.1 里只有无参的 `GetIl2CppFolder()`，反射拿到的 `MethodInfo` 是 `null`。

这个案例能讲出四层信息：

1. 反射把“编译期就能发现的错误”变成了“运行期才暴露”的问题；
2. 插件用反射是为了跨 Unity 版本兼容，代价是找不到方法时只能运行时兜底；
3. 修复方向是升级到受支持版本并固定包版本，而不是去改包缓存里的源码；
4. 排查方式是看异常文本里的方法签名，用 `GetMethods()` 打印实际存在的重载。

HybridCLR 的最小闭环也全部由反射串起来：

```csharp
// Editor：从当前 AppDomain 找已加载的热更新程序集
Assembly hotUpdate = AppDomain.CurrentDomain.GetAssemblies()
    .First(a => a.GetName().Name == "HotUpdate");

Type type = hotUpdate.GetType("HotUpdate.Hello");
type.GetMethod("Run").Invoke(null, null);
```

```csharp
// Player：从 StreamingAssets 读字节再 Load（IL2CPP 下由 HybridCLR 提供支持）
byte[] dll = File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath, "HotUpdate.dll.bytes"));
Assembly hotUpdate = Assembly.Load(dll);

Type type = hotUpdate.GetType("HotUpdate.Hello");
type.GetMethod("Run").Invoke(null, null);
```

面试时能补一句“这只是打通程序集划分和反射调用，真实热更新还要验证只替换 DLL、不重建 EXE 后行为变化”，可信度会明显不同。

## 12. 面试回答模板

> 反射是运行时按名字操作类型的能力：`Assembly` 找程序集，`Type` 找类型和成员，`MethodInfo.Invoke` 调用，`Activator` 创建实例，`GetCustomAttribute` 读特性。它适合编译期无法确定类型的场景，比如热更新入口、编辑器工具、序列化和依赖注入。代价是字符串查找、装箱和运行时检查带来的开销，以及 IL2CPP 下的 AOT 与裁剪限制：不能 `Reflection.Emit`，泛型实例要提前生成，只被反射引用的代码需要 `[Preserve]` 或 `link.xml` 保留。工程上的做法是启动时反射一次建注册表并缓存成 `MethodInfo` 或强类型委托，运行期不再查名字；能用接口和委托表达的地方不用反射。

一句话记忆：

> 反射解决“运行时才知道是谁”，特性负责“往元数据里贴标签”；用一次要缓存，进 AOT 要保留。

## 参考资料

- [Microsoft：System.Reflection 命名空间](https://learn.microsoft.com/zh-cn/dotnet/api/system.reflection)
- [Unity Manual：Managed code stripping](https://docs.unity3d.com/2022.3/Documentation/Manual/ManagedCodeStripping.html)
- [Unity Manual：IL2CPP Overview](https://docs.unity3d.com/2022.3/Documentation/Manual/IL2CPP.html)
- [Unity Scripting API：PreserveAttribute](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Scripting.PreserveAttribute.html)
