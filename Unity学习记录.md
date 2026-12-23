# Unity 学习记录

> 用于持续记录已经学习、正在学习和准备复习的 Unity 内容。

## 记录规则

- 对话中出现明确的 Unity、C#、算法或游戏开发知识点时，直接补充到本文档，不需要再次询问。
- “已经学习”表示已经接触并理解过，不等于完全熟练；需要加强的内容另外放入“需要复习”。
- 所有 Unity 组件、Inspector 界面、菜单路径和 API 默认以 **Unity 2022 LTS** 为讲解基准；其他版本存在明显差异时单独注明。

## 已经学习

### Unity 基础与组件系统

- Scene视图对齐游戏摄像机：在Hierarchy选中目标Camera，执行 `GameObject > Align View to Selected`，改变的是Scene编辑视角，不会移动游戏摄像机。反向操作 `GameObject > Align With View`（Windows默认Ctrl+Shift+F）会把选中摄像机的位置与朝向对齐到当前Scene视角。
- 对齐Scene视角是一次性操作，不等于持续跟随摄像机，也不保证画面与Game视图像素一致；窗口宽高比、投影设置、UI和显示效果等仍可能不同。查看摄像机实际输出应使用Game视图。
- GameObject 是容器，功能主要由 Component 组合而成；常用组件包括 Transform、Renderer、Collider、Rigidbody 和自定义 MonoBehaviour。
- Prefab Variant 与“继承”相似：基于父预制体保留关联并进行覆盖，但它不是 C# 类继承。
- 预制体实例中的部分结构受父预制体控制，不能直接删除时需要回到父预制体修改、解除关联或使用覆盖规则。
- MonoBehaviour 单例常用写法：`public static Instance { get; private set; }`，在 `Awake` 中检查重复并赋值；跨场景时使用 `DontDestroyOnLoad`。
- `UnitySingleton<T>` 不是 Unity 内置 API，而是项目常见的泛型 MonoBehaviour 单例基类。写成 `CheckIsClickUI : UnitySingleton<CheckIsClickUI>` 表示继承该基类并令 `T = CheckIsClickUI`，于是基类可以提供强类型的 `public static CheckIsClickUI Instance`，Lua 也能通过 `CS.CheckIsClickUI.Instance` 取得唯一实例。
- 泛型单例基类的具体行为取决于项目源码：通常在 Awake 中赋值 Instance、处理重复实例，可能选择是否调用 DontDestroyOnLoad；在没有看到 `UnitySingleton<T>` 实现前，不能假定它一定跨场景或一定会自动销毁重复对象。
- 从物体 A 指向物体 B 的方向向量使用 `B的位置 - A的位置`，即 `Vector3 offset = target.position - transform.position`；`offset.normalized` 得到长度为1的纯方向，`offset.magnitude` 得到两物体距离。减法顺序反过来，方向也会反过来。
- 让物体朝向目标可使用 `transform.rotation = Quaternion.LookRotation(direction)`；只在水平面转向时先将 `direction.y = 0`。移动时通常使用归一化方向乘速度和 `Time.deltaTime`，避免距离远近改变移动速度。
- Inspector 常用特性：
  - `[SerializeField]`：让私有字段显示并序列化。
  - `[Header("标题")]`：只负责 Inspector 分组显示。
  - `[Min(0)]`：限制 Inspector 中可输入的最小值，不会自动限制运行时代码赋值。

### 生命周期

- 已学习 `Awake`、`OnEnable`、`Start`、`Update`、`FixedUpdate`、`LateUpdate`、`OnDisable`、`OnDestroy` 的基本执行时机。
- 物理相关逻辑通常放在 `FixedUpdate`；跟随摄像机通常放在 `LateUpdate`，避免目标移动后摄像机晚一帧。
- 父子Hierarchy不决定MonoBehaviour的执行顺序：一帧中所有Update先完成，再进入LateUpdate；但父Update与子Update之间、父LateUpdate与子LateUpdate之间默认都没有先后保证。父Transform改变会立即影响子物体的世界变换，但子脚本在Update中读到本帧修改前还是修改后结果，仍取决于同阶段脚本顺序。
- 典型安排是角色Update移动、摄像机LateUpdate跟随。若摄像机和世界空间UI都在LateUpdate更新，二者顺序仍不保证，UI可能读取到摄像机上一帧状态；可用一个协调脚本依次更新，或用Script Execution Order/`DefaultExecutionOrder`控制不同脚本类型，数值越小越早执行。同一脚本类型的父子实例不能靠该配置指定实例顺序。
- Animator处于Normal Update Mode时，通常在脚本Update之后、LateUpdate之前写入当帧动画结果，因此LateUpdate适合读取动画后的角色或骨骼Transform；Animate Physics、手动Animator.Update或Playables需要单独确认时序。
- `SetActive(true/false)` 会触发 `OnEnable/OnDisable`，对象池使用时需要特别注意。
- 系统区分动画的三层状态：GameObject的 `activeSelf/activeInHierarchy` 是对象层总开关，`Animator.enabled` 是动画组件开关，Animator State是Controller内部Idle/Run/Attack等运行状态。Animator实际可运行近似要求 `gameObject.activeInHierarchy && animator.enabled`；改变动画State不会自动停用GameObject或Animator。
- `SetActive(false)` 使整个对象分支失效，Animator、Renderer、Collider和脚本等都停止正常参与场景，触发MonoBehaviour.OnDisable并停止该GameObject上的协程；`animator.enabled = false`只停止Animator评估，GameObject和其他组件仍活动，视觉上通常停留在最后写入姿态。
- Unity 2022.3的 `Animator.keepAnimatorStateOnDisable` 默认false：GameObject停用时清除当前Controller状态，重新激活后重新初始化；设为true可保留当前状态和已写入动画值。对象池更常见的安全做法是出池时显式清参数并 `Play(Idle, 0, 0)`，而不是无脑继承上一次攻击/死亡进度。
- `OnStateExit` 是Animator评估状态退出时的StateMachineBehaviour回调，不是GameObject停用通知；必须执行的业务清理使用MonoBehaviour.OnDisable/OnDestroy，不能只依赖OnStateExit。
- 区分几种“暂停”：SetActive(false)停用整个对象，Animator.enabled=false停止动画器评估，Animator.speed=0只把播放速度设为0，Time.timeScale=0只影响使用缩放时间的Animator，Culling Mode还可能让屏幕外Animator减少或完全停止更新。因此Animator与GameObject均启用不代表动画必然推进。

### C# 在 Unity 中的常用知识

- 掌握方法参数中的 `out`：调用方传入变量的存储位置，调用前不必赋值，被调用方法必须在每条正常返回路径写入；常与bool返回值组成Try模式，bool表示成功与否，out带回具体结果。Unity的 `Physics.Raycast(..., out RaycastHit hit)`、`TryGetComponent(out T)` 和Dictionary.TryGetValue均采用这种设计；可用 `out T value`现场声明，已有变量用 `out value`，不关心结果时用 `out _`。
- 区分参数 `out` 与 `ref`：out主要由方法产出且方法必须赋值，ref要求调用前已有值并允许方法读写；参数中的out写回与 `IEnumerable<out T>` 的泛型协变是两套不同语义。
- 开始系统学习空值与异常：普通C#对象可使用 `?.`、`??`、`??=` 和Nullable值类型；`!`只压制可空分析警告，不执行运行时保护。异常处理中try包围可能失败操作，catch应处理具体可恢复异常，finally用于必要清理，重新抛出优先使用 `throw;` 保留原始堆栈。
- UnityEngine.Object同时关联C#托管包装器与Unity原生对象；Destroy后可能原生对象已销毁但托管包装仍存在，Unity重载 `==` 使其表现为null。`?.`、`??`、`is null`、ReferenceEquals不使用Unity的重载假null规则，对可能已销毁的GameObject/Component应优先 `if (target == null)` 后再访问。
- 区分Try模式和异常：Dictionary查找、射线未命中、用户输入无效等预期业务分支使用Try/bool；状态损坏、参数违反约定和无法继续的外部操作失败才使用异常。真正抛异常与堆栈展开成本高，不应在Update/大循环中把异常当普通控制流。
- 补齐Unity异常管理：Awake/Start/Update等回调的未捕获异常通常由Unity记录并结束本次调用，但不会自动禁用脚本或回滚已发生的副作用；协程后续帧抛错通常会终止该协程，StartCoroutine外层try无法捕获延后异常；Task/UniTask异常沿await传播，顶层Forget必须观察或记录异常。
- 明确Unity API失败不一定抛异常：射线、TryGetComponent、TryGetValue等使用bool/null，UnityWebRequest检查result/responseCode/error，资源加载检查null；只有当前业务无法继续时才把失败转换为异常。Debug.LogError只是输出后继续执行，throw才中断正常流程；Debug.LogException用于记录已有异常及堆栈，Application.logMessageReceived只负责日志收集，不等于catch或状态恢复。
- 开始系统学习值类型、引用类型、class、struct与装箱：值类型赋值复制字段数据，引用类型赋值复制对象引用；方法参数默认按值传递，所以引用类型参数复制引用，能修改同一对象，但在方法内重新赋值不会替换调用者变量。
- 修正类型分类表述：引用类型不只有普通class，还包括interface、数组和delegate；string本质是密封class。引用可类比地址但不是C++裸指针，GC可能移动对象。两个变量复制同一引用后，修改对象成员会影响共享对象，但把其中一个变量重新指向新对象不会改变另一个变量。
- `struct`、enum及int/float/bool等基础值类型赋值时复制数据，应称为“值类型”而不是“值引用”；int是 `System.Int32` 结构体别名。struct中若包含引用字段，整体复制仍只是浅复制该字段中的引用。
- Unity的Vector2/Vector3/Quaternion/Color/RaycastHit等是struct；读取Transform.position或List中的struct元素时取得值副本，修改后需要写回。struct包含List等引用字段时，复制struct只会复制该引用，两个struct副本仍可能共享同一List。
- 不使用“值类型一定在栈、引用类型一定在堆”的绝对说法；class中的struct字段、值类型数组、闭包与装箱会改变实际存放位置。装箱是把值类型包装为object/接口引用，通常产生托管分配；泛型集合能避免非泛型object容器造成的装箱。
- 深入装箱边界：装箱复制当时的值到托管对象，原变量后续修改不影响箱中数据；拆箱必须先转换回装箱时的准确值类型，例如boxed short不能直接拆成int。struct赋给接口变量通常也会装箱，泛型接口约束在许多调用路径可避免先转成接口对象；最终分配以Unity后端和Profiler为准。
- 装箱后的值与原变量独立；普通拆箱再次得到副本，修改副本不会改变盒内值。常规更新方式是修改拆箱值后重新装箱，让object变量指向新的盒子。可变struct经由同一盒子的接口引用调用变更方法、反射或unsafe存在修改盒内副本的例外，但不应作为普通业务设计依赖。
- 理解装箱的性能影响链：值类型转object时创建带对象头/类型信息的托管对象并复制数值；临时盒子失去引用后成为垃圾，GC随后扫描回收。单次装箱通常无关紧要，但1000个单位每帧各装箱一次在60FPS下约为60000次/秒，会增加分配与GC工作，可能造成帧耗时尖峰。装箱是可回收垃圾而非必然内存泄漏，是否优化以Profiler的GC.Alloc为准。
- 装箱并非C#独有：它主要是.NET/CLR值类型系统机制，F#、VB.NET等.NET语言也会遇到；Java有基本类型与Integer等包装类的自动装箱，但模型不同；C++可用std::any/variant/类型擦除实现类似通用包装，却没有CLR式统一自动装箱。Unity IL2CPP最终生成C++仍必须保留C#装箱语义和可能的托管分配。
- C# 与 C++ 继承的主要区别；C# 类只支持单继承，但可以实现多个接口。
- 掌握C#虚方法继承：父类用 `virtual` 提供可重写的默认实现，子类用 `override` 重写，通过父类引用调用时仍按对象运行时真实类型执行子类版本；子类可用 `base.Method()` 复用父类逻辑。`abstract`要求具体子类实现，`new`只是隐藏同名方法而不形成虚方法多态。
- 掌握C#字符串插值：字符串使用 `$"...{变量或表达式}..."` 插入内容，`:F2` 等格式说明符控制显示格式，`{{`/`}}`输出花括号。插值会产生结果字符串，Unity高频Update、大量单位UI刷新和日志中需要避免无意义的重复构造，并以Profiler的GC.Alloc判断是否优化。
- `as` 是安全的尝试转换：成功返回目标引用，失败返回 `null`；现代 C# 常用 `is T value` 模式匹配。
- C# `event` 是同步的一对多通知机制，`Invoke` 默认会立即执行订阅方法，不等于消息队列。
- 系统梳理委托关系：`delegate`用于声明类型安全的方法类型；`Action`是无返回值的预定义泛型委托；`Func`是有返回值的预定义泛型委托，最后一个泛型参数代表返回类型；`event`在委托基础上限制发布权限，外部只能 `+=/-=`，只有声明者可以赋值和Invoke。
- 明确Action/Func泛型参数：`Action<T1,T2>`中的类型全部是方法输入参数，返回值固定为void；`Func<T1,T2,TResult>`中最后一个类型是返回值，前面的类型全部是输入参数。`Func<int,bool>`表示保存“接收int、返回bool”的方法，而不是“Func本身作为返回值”。无泛型参数的 `Action` 对应 `void Method()`，`Func<int>` 对应 `int Method()`。
- 确认Action与Func本质上都是系统预定义泛型委托，核心区别就是Action返回void而Func具有返回值。实际注意：Func作为多播委托直接Invoke时只取得最后一个方法的返回值；可等待异步回调优先使用 `Func<Task>` 而不是容易形成 `async void` 的Action；`ref/out/in`等特殊签名通常需要自定义delegate。
- 建立C#/C++对应：C#委托概念与C++函数对象相近，但类型角色最接近 `std::function<R(Args...)>`；C++函数对象是重载 `operator()` 的对象，函数指针只保存特定函数地址，std::function可统一包装函数、Lambda和Functor。C#委托可理解为目标对象加方法，多播委托还保存调用列表；C++没有直接对应event的语言关键字。
- 对比C#泛型与C++模板：C++模板以编译期实例化/代码生成为核心，可使用特化、非类型参数、参数包、Concepts/SFINAE和模板元编程；C#泛型是运行时类型系统的一部分，IL保留泛型元数据，通过 `where T` 的基类、接口、class/struct/new()/unmanaged等约束证明可用能力，不支持C++式特化与非类型泛型参数。
- C#泛型方法不能像C++模板一样仅假设T存在某成员或运算符；需要接口/基类约束。C#接口和委托支持 `out/in` 协变逆变，但 `List<Dog>` 不能转换成 `List<Animal>`。Unity IL2CPP为AOT环境，需要关注泛型实例化、泛型共享和HybridCLR补充元数据。
- 掌握泛型协变与逆变：`out T`表示接口/委托只生产T，`Dog→Animal`时 `IProducer<Dog>→IProducer<Animal>`，方向相同；`in T`表示只消费T，能处理Animal的 `IConsumer<Animal>` 可当作只需处理Dog的 `IConsumer<Dog>`，方向相反。`List<T>`同时读写T，因此不变；`Func<in T,out TResult>`的输入逆变、输出协变。
- 区分普通继承和泛型变体：普通继承回答“Dog能否当Animal、能否使用基类成员”；协变/逆变回答“套上泛型后Generic<Dog>与Generic<Animal>能否安全替换”。直观类比是Dog工厂可当Animal工厂（协变）、Animal医生可当Dog医生（逆变）、Dog笼子不能当Animal笼子（List不变，防止放入Cat）。
- 明确协变不会改变集合中对象的运行时真实类型：`IEnumerable<Dog>`转为 `IEnumerable<Animal>` 后，通过Animal引用调用virtual方法仍执行Dog的override。若父方法非virtual或子类使用 `new` 隐藏，则通过Animal引用调用基类版本；这是虚方法多态/方法隐藏问题，不是协变造成的。
- 了解协变逆变的使用频率：日常经常间接使用IEnumerable、IReadOnlyList、Action、Func、IComparer等系统变体类型，但业务代码较少主动声明out/in；自定义变体主要用于框架和公共API。面试应能解释IEnumerable协变、Action逆变和List不变，不必为了使用语法强行设计接口。
- `Action<T>`作为回调参数时保存的是调用者传入的方法，`callback?.Invoke(result)`表示有回调时同步调用并传递结果，不是当前方法的return返回值。普通多播委托可通过 `+=` 保存多个方法并按调用列表执行。
- 掌握无形参Lambda：左侧必须写空参数列表 `() => ...`；一条表达式可直接写，多个语句使用 `() => { ... }`，有返回值时可用 `Func<int> getter = () => value`。Unity Button.onClick无参数，可直接AddListener(() => Method())；Toggle.onValueChanged会传bool，即使不用也应写 `_ => Method()`，不能写成无参Lambda。
- Unity事件订阅通常在 `OnEnable` 使用 `+=`，在 `OnDisable` 使用 `-=`；尤其要清理长生命周期或static事件。使用Lambda订阅后若要取消，应保存同一个委托实例，重新写一个外观相同的Lambda通常无法取消原订阅。
- `UnityEvent` 支持 Inspector 配置，使用 `AddListener`、`RemoveListener`、`Invoke`；纯代码业务通常优先使用 C# `event`。
- Unity 消息机制包括生命周期消息、`SendMessage`、UI EventSystem、C# event 和 UnityEvent；真正的消息队列需要显式入队和延后消费。
- C# 原地排序常用 `Array.Sort(array)` 和 `List<T>.Sort()`；升序比较器应在左值小于右值时返回负数、相等返回0、左值大于右值时返回正数。可用 `a.CompareTo(b)` 升序、`b.CompareTo(a)` 降序，不应只返回1和-1而遗漏相等情况。
- `list.Sort((a, b) => a.score.CompareTo(b.score))` 可按字段排序；多条件排序时先比较主字段，主字段相等再比较次字段。让类型具备默认排序规则可实现 `IComparable<T>`，把外部排序策略封装成可复用对象可实现 `IComparer<T>`。
- LINQ 的 `OrderBy/OrderByDescending/ThenBy` 返回新的延迟查询结果，不直接修改原集合，通常需要 `ToList()`；它写法直观且排序稳定，但会产生额外枚举和集合分配，频繁的 Unity 每帧逻辑通常优先复用列表并调用 `Sort`。轮播层级应按虚拟 depth 从小到大排序，再依次 `SetSiblingIndex`，让最靠前的 Item 最后绘制。
- 已系统学习C#常用集合：数组适合固定长度；`List<T>`是有序动态数组；`Dictionary<TKey,TValue>`通过唯一Key快速查Value；`HashSet<T>`保存不重复元素；`Queue<T>`先进先出；`Stack<T>`后进先出。Dictionary读取未知Key优先使用 `TryGetValue`，Unity Inspector/JsonUtility默认不能直接序列化普通Dictionary。
- 明确 `List<T>` 不是单向或双向链表，而是底层数组容量不足时自动扩容的动态数组；C#真正的双向链表是 `LinkedList<T>`。已知节点时LinkedList插入/删除方便，但不支持List那样的O(1)下标随机访问，Unity常规业务仍以List更常见。
- 已学习LINQ的 `Where`、`Select`、`FirstOrDefault`、`Any`、`All`、`OrderBy/ThenBy`、`Count/Sum`、`Distinct`、`GroupBy` 和 `ToList`；多数LINQ查询具有延迟执行特征，`ToList/ToArray`会立即执行并创建结果集合。LINQ适合低频查询，高频Update路径需要关注迭代器、闭包、排序和临时集合产生的GC，并通过Profiler判断。
- 补充LINQ常用分类：`Contains`判断包含，`Skip/Take`实现分页，`ToDictionary`按Key/Value选择器生成Dictionary；`ToDictionary`遇到重复Key会抛异常。
- 理解LINQ括号内Lambda的角色：它是传给LINQ方法的函数参数。`Where`接收类似 `Func<T,bool>` 的判断函数并对每个元素调用，返回true时保留；`Select`使用Lambda返回转换结果，`OrderBy`使用Lambda返回排序Key。`numbers.Where(x => x >= 5)`等价于先定义 `bool IsQualified(int x)` 再调用 `numbers.Where(IsQualified)`。
- 明确普通LINQ的使用前提：引用 `System.Linq`，查询对象实现 `IEnumerable<T>`。数组、List、LinkedList、HashSet、Queue、Stack和Dictionary都可以使用；Dictionary默认枚举 `KeyValuePair<TKey,TValue>`，也可以查询Keys或Values。单个Enemy/GameObject不是集合，不能直接Where；集合为null也不能查询。

### C# 反射与特性

- 反射是运行时按名称读取程序集元数据并据此操作：`Assembly` 找程序集、`Type` 找类型与成员、`MethodInfo.Invoke` 调方法、`Activator.CreateInstance` 建实例、`GetCustomAttribute` 读特性；适合编译期无法确定类型的场景，如热更新入口、编辑器工具、第三方序列化和依赖注入。
- `Type` 的三种来源要分清：`typeof(T)` 是编译期类型，`obj.GetType()` 返回运行时真实类型且不可重写，`Type.GetType("命名空间.类型, 程序集名")` 需要程序集限定名；只写类型名时只在当前程序集与 mscorlib 里找，业务类型应改用 `typeof(X).Assembly.GetType(...)`。
- `GetMethod`/`GetField` 的默认 `BindingFlags` 是 `Public | Instance | Static`，不含 `NonPublic`：读私有成员必须显式加 `NonPublic`，`DeclaredOnly` 表示不向父类查找；同名重载不传 `typeof` 参数数组会抛 `AmbiguousMatchException`，找不到返回 `null`。
- `Invoke` 的实参是 `object[]`，值类型会装箱，返回值是 `object` 需拆箱；静态方法的 target 传 `null`，实例方法与目标类型不符抛 `TargetException`，参数个数或类型不匹配抛 `ArgumentException`。
- 结构体的 `FieldInfo.SetValue`/`PropertyInfo.SetValue` 改的是装箱副本：反射设置 struct 字段后必须拆箱写回原变量，否则原值不变；这与装箱后原变量与盒子相互独立是同一机制。
- 特性只是元数据标记，本身不会执行：`AttributeUsage` 控制可贴位置、能否重复、是否可继承，读取用 `GetCustomAttribute<T>()`/`IsDefined()`；`[Range]`/`[Header]` 由 Inspector 读，`[Preserve]` 由 linker 读，`[Obsolete]` 由编译器读，运行时改字段不会触发特性校验。
- 自定义特性只能保存基本值类型、`string`、`Type`、枚举及其一维数组，不能放委托、任意对象实例或泛型集合。
- IL2CPP/AOT 下反射有三条硬限制：不能 `Reflection.Emit`；`MakeGenericType`/`MakeGenericMethod` 用到的泛型实例必须已被 AOT 提前生成，否则运行时报错；只被反射引用的成员会被裁剪，需要 `[Preserve]`、`link.xml` 或降低 Managed Stripping Level（Mono 默认 Disabled，IL2CPP 默认 Minimal）。
- IL2CPP 下 `Assembly.Load(byte[])` 默认不可用，动态加载程序集要靠 HybridCLR 这类解释器方案；因此 Editor 从 AppDomain 取已加载程序集、Player 从 StreamingAssets 读字节再 Load，是两条不同的代码路径。
- 反射性能慢在字符串查找、参数装箱和 `Invoke` 的运行时检查：工程做法是启动时反射一次建注册表并缓存 `MethodInfo`，进一步用 `Delegate.CreateDelegate` 转成强类型委托，运行期不再查名字，用 Profiler 的 GC.Alloc 与 Deep Profile 验证。
- 反射不能替代接口与事件：它在插件、热更新、编辑器工具这类“运行时才知道类型”的边界上合理，业务内部用接口、委托和事件更安全也更快。

### 协程与异步

- 复习协程最小链路：IEnumerator是状态机，StartCoroutine注册给Unity，MoveNext执行到yield，Current提供等待对象，条件满足后继续MoveNext，返回false或yield break结束。Coroutine是Unity控制句柄，不是IEnumerator或业务返回值。停用GameObject/销毁MonoBehaviour会停止其协程，仅将MonoBehaviour.enabled设为false不会自动停止。
- 明确UniTask与协程的替代关系：绝大多数常见yield等待可用UniTask表达，但无需完全替代。简单逐帧时序和已有IEnumerator代码可保留；资源/网络/场景初始化等需要返回值、异常、组合和取消的流程更适合UniTask。生命周期不完全相同：GameObject停用会停止协程，而destroyCancellationToken只在销毁时取消；需要OnDisable取消必须另管Token。`UniTask.NextFrame`才更接近 `yield return null`，Yield不保证严格下一帧。
- 进入Task/UniTask阶段：当前Chaos Kitchen的manifest尚未安装UniTask，先学习原理，不立即修改工程依赖。Unity实用范围收紧为await执行顺序、PlayerLoop/主线程、destroyCancellationToken生命周期取消和Forget异常观察四点；AsyncEnumerable、Channel、ReactiveProperty和复杂PlayerLoopTiming暂不作为主线。
- 掌握UniTask按钮最小用法：Button的void监听函数作为顶层入口，调用返回 `UniTask` 的业务方法并使用 `Forget(Debug.LogException)`；业务方法通过await等待Delay，通过 `destroyCancellationToken` 在物体销毁时取消，并使用try/catch/finally处理取消和恢复UI状态。await等待期间不会阻塞Unity主线程，也不会因此自动创建新线程。
- 掌握 `UniTask<T>` 的结果传递：异步方法完成后通过return产生T结果，调用方通过 `T result = await MethodAsync()` 取得结果。资源加载可封装为 `UniTask<GameObject>`，内部等待ResourceRequest、验证asset并return预制体，外层取得结果后再Instantiate；相比协程回调，调用链和异常传播更直接。
- 掌握 `UniTask.WhenAll`：连续await表示存在顺序的串行等待，先创建多个UniTask再WhenAll表示并发等待，总耗时通常接近最慢任务而不是各任务耗时相加；WhenAll也可用元组取得多个 `UniTask<T>` 的结果。并发不等于多线程，独立任务才适合并发；任一任务失败会使组合等待抛异常，但不会天然强制停止其他已启动任务。
- 含有 `yield` 的 `IEnumerator` 方法会被编译为状态机对象；调用方法先得到 IEnumerator，`MoveNext()` 执行到下一个 `yield`，`Current` 保存这次 yield 产出的等待对象，Unity 根据它决定何时继续推进。
- IEnumerator 是协程使用的状态机/迭代器对象，不等于 `Coroutine`；`StartCoroutine(IEnumerator)` 把它交给 Unity 主线程的 PlayerLoop 调度，并返回一个可用于停止或等待该协程的 Coroutine 句柄，不会创建新线程。
- `yield return null` 表示等待下一帧；`yield break` 表示立即结束当前迭代器/协程。
- 常见等待对象还包括 `WaitForSeconds`、`WaitForSecondsRealtime`、`WaitForFixedUpdate`、`WaitForEndOfFrame`、`WaitUntil`、`WaitWhile`、`AsyncOperation` 和 UnityWebRequest 的异步操作；`yield return 子IEnumerator` 可等待子流程结束。
- 常用 API 包括 `StartCoroutine`、`StopCoroutine` 和 `StopAllCoroutines`；停止时应保存并传入同一个 IEnumerator 或 Coroutine 句柄，不要启动一个新 IEnumerator 再拿它去停止旧协程。
- 可以通过 `yield return StartCoroutine(...)` 或 `yield return 子协程()` 组织嵌套时序。
- 协程本身不是普通返回值函数；需要传出异步结果时可以使用回调、共享状态或改用 async/await。
- 已了解 UniTask：面向 Unity PlayerLoop 的轻量 `async/await` 方案，可等待延时、场景、资源和网络等异步操作；需要注意生命周期取消。

### AssetBundle 与热更新

- AssetBundle 用于把资源打包并在运行时加载；已学习 `AssetBundle.LoadFromFileAsync`、`LoadAssetAsync`、Request 对象和协程等待。
- 异步加载结果来自 `AssetBundleRequest.asset`，回调只是把加载完成的结果传给调用者，不是协程必须具备的结构。
- 示例中的 `loadedAsset` 只是保存转换结果的局部变量，真正的资源由 `AssetBundleRequest.asset` 提供；`callback?.Invoke(loadedAsset)` 是调用外部传入的 Action，不是协程的 return 返回值。
- 已接触资源热更新的一般流程：版本清单、远端比较、下载 AB 包、校验、加载与缓存。
- 已接触 Lua 代码热更新的基本思想：C# 保持稳定框架，Lua 脚本负责可替换业务逻辑。
- Chaos Kitchen 曾在 Unity `2022.1.25f1` 中通过未绑定版本标签的 Git 地址安装 HybridCLR 8.14.1，出现 `MethodHook: targetMethod ... can not be null`。原因是插件通过反射寻找 `UnityEditorInternal.IL2CPPUtils.GetIl2CppFolder(out bool)`，而 Unity 2022.1 实际只有无参 `GetIl2CppFolder()`，导致目标 MethodInfo 为 null；这是编辑器插件与 Unity 内部 API 版本不兼容，不是游戏业务代码错误。
- HybridCLR 官方当前支持 Unity LTS 系列，包括 `2022.3.x`。不能把同属 `UNITY_2022` 宏理解成所有 Unity 2022 小版本的内部 API 都兼容。项目不使用代码热更新时应从 Package Manager 或 `Packages/manifest.json` 移除 HybridCLR；需要使用时应升级到受支持的 2022.3 LTS 并固定经过验证的包版本。不要直接修改 `Library/PackageCache` 中的 Hook 源码，因为它是可重新生成的包缓存。
- Windows 构建时出现 `Could not set up a toolchain for Architecture x64`，本地检查确认 Standalone 的 `scriptingBackend: 1` 表示正在使用 IL2CPP。IL2CPP 会先把 C# 转成 C++，再调用本机 C++ 工具链生成程序，因此需要 Visual Studio C++ 编译器和 Windows SDK；当前电脑已安装 VS 2022 C++ 工具，但未检测到 Windows SDK。普通 Demo 不需要 HybridCLR/IL2CPP 时，可在 Player Settings 将 Scripting Backend 改回 Mono 后直接构建；需要 IL2CPP 时，应通过 Visual Studio Installer 补装 Windows 10/11 SDK 和对应 MSVC x64/x86 工具。
- 在2022.3正确工作区再次实机确认：Unity的WindowsStandaloneSupport包含完整IL2CPP构建变体，VS 2022的MSVC 14.44和x64 `cl.exe` 也存在，但 `C:/Program Files (x86)/Windows Kits/10` 只有Catalogs、Debuggers等组件，缺失SDK必需的 `Include`、`Lib`、`bin` 与 `rc.exe`，属于Windows SDK安装不完整。应在Visual Studio Installer中修改VS 2022，安装“使用C++的桌面开发”、MSVC v143 x64/x86和一个完整Windows 10/11 SDK；若组件显示已选却仍缺文件，应取消后应用，再重新勾选安装或执行修复。
- Windows SDK修复后已复查通过：VS 2022同时识别MSVC x64/x86和Windows 11 SDK `10.0.26100.0`，SDK目录已包含 `Include/10.0.26100.0/um/Windows.h`、`Lib/10.0.26100.0/um/x64/kernel32.lib` 与 `bin/10.0.26100.0/x64/rc.exe`，满足Windows x64 IL2CPP工具链的关键条件；下一步需重启Unity使其重新探测环境。
- Unity编辑器版本升级应在副本中进行，因为项目数据升级后通常不能可靠降级。关闭Unity后，只复制 `Assets`、`Packages`、`ProjectSettings` 到新目录即可保留资源及meta、包配置、场景和项目设置；`Library`、`Temp`、`Logs`、`obj`、旧构建目录和 `.plastic` 工作区缓存无需复制。通过Unity Hub把新目录添加为项目并指定Unity 2022.3 LTS打开，等待重新导入和API Updater完成。
- Chaos Kitchen升级顺序固定为：保留2022.1原工程 → 使用Personal许可证可运行的Unity 2022.3.62f1打开副本 → 检查并升级URP等包 → 清空Console错误 → 运行三个场景和完整流程 → 先完成一次普通Mono构建 → 再安装HybridCLR、切换IL2CPP并验证热更新。不要同时进行Unity升级和HybridCLR接入，否则出现问题时难以判断来源。
- Unity 2022.3.63f1开始进入3-year/Extended LTS阶段，后续2022.3.76f1等Extended LTS构建要求Unity Industry或Enterprise许可证，Personal许可证会显示License error。当前个人学习工程选择2022.3.62f1；安装新版本前需要同时核对“技术兼容性”和“许可证可用性”。
- 已完整阅读HybridCLR官方“快速上手”：官方最小目标是创建 `HotUpdate` 程序集，基础包在运行时加载 `HotUpdate.dll.bytes` 并输出 `Hello, HybridCLR`，随后只重新编译和替换该DLL，使输出变为 `Hello, World`，由此验证代码热更新闭环。
- C#中的 `Assembly`（程序集）不是汇编语言，而是编译后的一组代码与类型信息的容器，常见文件形式是 `.dll` 或 `.exe`。`.asmdef` 只是告诉Unity“哪些源代码共同编译成哪个程序集”的配置文件，`HotUpdate.asmdef` 最终让目录内脚本编译为 `HotUpdate.dll`；运行时的 `System.Reflection.Assembly` 对象则代表已经加载进当前进程的程序集，可以通过 `GetType`、`GetMethod` 查找其中的类和方法。
- `.asmdef` 资源文件名与内部程序集名是两个字段：即使文件已重命名为 `HotUpdate.asmdef`，内部 `name` 仍可能保留为 `NewAssembly`。`Assembly.GetName().Name`、HybridCLR Settings中的Hot Update Assemblies以及加载代码匹配的都是真正的内部名称；三处应统一为 `HotUpdate`。否则使用 `First(a => a.GetName().Name == "HotUpdate")` 会因找不到元素抛出 `InvalidOperationException: Sequence contains no matching element`。
- 官方环境要求包括Unity 2022.3.0+、对应平台的Build Support (IL2CPP)、Git，以及Windows上的Visual Studio 2019+、Unity游戏开发与C++游戏开发组件。安装包后还必须执行 `HybridCLR/Installer...` 完成运行时初始化；仅添加Package不等于完成接入。
- 热更新代码应放入独立目录和asmdef，例如 `Assets/HotUpdate/HotUpdate.asmdef`；在 `HybridCLR/Settings` 的 Hot Update Assemblies 中加入 `HotUpdate`。如果AOT主工程仍使用最顶层的Assembly-CSharp，应关闭HotUpdate.asmdef的Auto Referenced，防止AOT程序集误引用热更新程序集。
- Player Settings需要使用IL2CPP和`.NET Framework` API Compatibility Level。AOT启动加载器保留在Assembly-CSharp：Editor中不要重复 `Assembly.Load`，而是从当前AppDomain取得已加载的HotUpdate程序集；Player中从StreamingAssets读取字节并调用 `Assembly.Load(byte[])`，再通过反射或统一入口调用热更新代码。
- 打包前必须执行 `HybridCLR/Generate/All`，把 `HybridCLRData/HotUpdateDlls/StandaloneWindows64/HotUpdate.dll` 复制为 `Assets/StreamingAssets/HotUpdate.dll.bytes` 后再Build。验证更新时只执行 `HybridCLR/CompileDll/ActiveBuildTarget`，将新DLL替换到已构建程序的 `XXX_Data/StreamingAssets` 后重新运行。
- Chaos Kitchen首轮接入不会立即迁移现有Player、柜台、UI和排行榜脚本：它们继续作为AOT Assembly-CSharp运行，只创建隔离的HotUpdate测试程序集和入口，跑通后再逐个评估可热更新模块。官方文档的Git裸地址适合体验，但本项目会固定经过验证的tag或commit，避免Package主分支升级再次破坏兼容性。
- Unity版本升级后如果普通业务脚本因 `using Mono.Cecil;` 报 `CS0246`，应先检查正文是否真的使用了该库。`Mono.Cecil` 是用于读取和修改程序集的工具库，不是普通运行时代码的必需依赖；像 `ScoreUI.cs` 这种未使用的引用应直接删除，不要为了消除一个无用的 `using` 而额外安装包。未使用的 `using Unity.VisualScripting;` 也可以一并清理。
- HybridCLR Installer生成的项目根目录 `HybridCLRData/` 是可重新生成的本地工具链和编译缓存，官方示例也将其整体忽略，不应提交到版本库。需要提交的是 `Packages/manifest.json`、`Packages/packages-lock.json`、`ProjectSettings/HybridCLRSettings.asset`，以及后续创建的 `Assets/HotUpdate`、加载脚本和需要随包发布的资源。Plastic/UVCS项目应在根目录 `ignore.conf` 中加入 `/HybridCLRData`，必要时同时忽略 `/Assets/HybridCLRBuildCache` 和对应 `.meta`。
- Chaos Kitchen已完成HybridCLR的Editor阶段验证：`LoadDll` 从当前AppDomain取得 `HotUpdate` 程序集，通过反射找到 `Hello.Run()` 并成功输出 `Hello, HybridCLR`。这证明asmdef程序集划分、HybridCLR Settings登记和主程序集反射调用均已打通；尚需继续验证Generate/All、Player中的DLL字节加载、IL2CPP构建以及只替换DLL后的真实热更新。
- Editor中输出 `Hello, HybridCLR` 只是验证程序集划分和反射调用，不等于发生了热更新。真实代码热更新的最低判断标准是：先用V1的 `HotUpdate.dll.bytes` 构建基础EXE，之后修改热更新代码并只执行 `HybridCLR/CompileDll/ActiveBuildTarget`，把V2 DLL替换到已构建程序的 `XXX_Data/StreamingAssets`，完全不重新Build EXE，重启程序后行为由V1变为V2。
- 构建时出现 `MethodBridge.cpp DEVELOPMENT flag not found. Please run HybridCLR/Generate/All before building` 表示必要生成文件尚不存在，不能靠反复点击Build解决。正确顺序是先补齐IL2CPP系统工具链，再运行 `HybridCLR/Generate/All`，确认生成 `HybridCLRData/Generated/MethodBridge.cpp` 与 `HybridCLRData/HotUpdateDlls/StandaloneWindows64/HotUpdate.dll`，复制DLL到StreamingAssets后才进行Player Build。
- `Generate/All` 不需要在每次修改热更新代码后执行：它主要服务于“构建新的基础主包”，首次接入、切换BuildTarget、修改AOT代码或HybridCLR程序集配置、升级Unity/HybridCLR，以及每次正式重新发布主包前应执行。基础包发布后，如果只修改HotUpdate程序集并发布代码补丁，通常只运行 `HybridCLR/CompileDll/ActiveBuildTarget` 生成新DLL，不执行Generate/All，也不重新Build EXE；否则就失去了验证热更新的意义。
- 若Console同时出现许多 `Building ... .obj failed with output`，应查看每条后面的第一条编译器错误；本次十余个并行C++任务都因同一个 `Il2CppCompatibleDef.h: fatal error C1189: please run HybridCLR/Generate/All` 失败，并不代表有十余种源码问题。Editor.log调用栈进入 `BuildPlayerWindow` 也能证明执行的是普通Build，而不是HybridCLR Generate命令。
- 商业项目会在启动阶段先读取远端版本清单，比较本地版本，下载新的热更新DLL到 `persistentDataPath` 临时文件，完成大小与Hash校验后再替换正式文件；加载时优先选择已下载版本，失败时回退到包内StreamingAssets版本，再调用 `Assembly.Load(byte[])`。代码DLL热更新与AssetBundle/Addressables资源热更新是两条链路，需要由同一版本清单协调兼容关系。
- 若热更新代码使用了主包AOT中缺失的泛型实例，可能还要在执行热更新代码前通过 `RuntimeApi.LoadMetadataForAOTAssembly` 加载补充元数据；补充元数据必须来自构建该基础包时保存的裁剪AOT DLL，不能在每次热更新时随意换成最新重新生成的AOT DLL。
- HybridCLR支持在热更新程序集内定义 `MonoBehaviour`，可由同一热更新程序集中的入口执行 `new GameObject()` 与 `AddComponent<Print>()` 动态挂载；程序集加载后，Unity仍会正常调用该组件的Awake/Start/Update等生命周期。首次在热更新代码中新增GameObject等AOT API用法时，应重新执行Generate/All并发布新基础包，使link.xml保留可能被UnityLinker裁剪的构造函数和方法。
- 把热更新MonoBehaviour直接挂在随主包构建的Scene、Resources Prefab或ScriptableObject上可能在构建时无法正确建立脚本类型映射，运行时出现Missing Script。需要挂热更新脚本的Prefab/Scene应打成AssetBundle，在实例化资源之前先加载HotUpdate DLL，再加载AB并实例化资源；“代码动态AddComponent”不需要AssetBundle，而“序列化资源还原热更新脚本”需要代码DLL与AB资源更新链路配合。

### 对象池

- 对象池通过复用对象减少频繁的 `Instantiate`、`Destroy` 和 GC；基本操作是 `Get` 与 `Release`。
- 池中有空闲对象就取出并激活，没有时才创建；归还时重置状态、隐藏并重新入池。
- 已了解预热、队列保存空闲对象、使用 HashSet 防止重复归还，以及 `OnEnable/OnDisable` 带来的生命周期问题。
- Unity 2022 可使用 `UnityEngine.Pool.ObjectPool<T>`，通过 createFunc、actionOnGet、actionOnRelease、actionOnDestroy、collectionCheck 和 maxSize 配置创建、取出、归还、销毁及重复归还检查；同一对象不能在未再次 Get 前重复 Release。
- 对象池和线程池都使用“昂贵资源复用”的池化思想，但对象池不负责并发调度，Unity 对象通常仍要在主线程操作。
- Go 的 goroutine、sync.Pool 或 Kotlin Coroutine 示例不是 Unity C# 协程代码；Unity 一般池化子弹、特效、敌人和 UI Item，而不是直接复用编译器生成的协程状态机。
- 已创建示例：`Unity示例/对象池/SimpleGameObjectPool.cs`。

### 物理、触发器与动画

- Collider 负责定义碰撞范围；勾选 Collider 的 `Is Trigger` 后，它成为触发器，不再产生普通的碰撞阻挡和推开效果，但物理系统仍能检测其他 Collider 是否进入、停留或离开该范围。
- 三维触发器回调是 `OnTriggerEnter(Collider other)`、`OnTriggerStay(Collider other)`、`OnTriggerExit(Collider other)`，分别表示进入一次、物理更新期间持续停留、离开一次；`other` 是对方的 Collider，可以通过 `CompareTag`、Layer、`TryGetComponent` 或 `GetComponentInParent` 确认目标身份。
- 三维触发器正常回调通常要求双方都有启用的 Collider、至少一方 Collider 勾选 `Is Trigger`，并且至少一方物体参与 Rigidbody 物理；静态 Collider 与静态 Trigger 的组合通常不会产生期望的触发回调。是否交互还受 Physics 的 Layer Collision Matrix 影响。
- 二维触发器使用 `Collider2D/Rigidbody2D` 和 `OnTriggerEnter2D/Stay2D/Exit2D(Collider2D other)`；三维与二维物理组件、回调不能混用。
- 普通碰撞使用 `OnCollisionEnter/Stay/Exit(Collision collision)`，会产生物理接触和阻挡；Trigger 使用 `OnTriggerEnter/Stay/Exit(Collider other)`，只报告范围重叠。常见 Trigger 用途包括拾取物、伤害区域、检查点、开门区域和 AI 感知范围。
- Trigger 回调来自物理更新，依赖持续逻辑时不要把 `OnTriggerStay` 当成普通 `Update`；带 Rigidbody 的移动物体通常应在 `FixedUpdate` 中通过力、速度或 Rigidbody 移动 API 更新。
- `Physics.Raycast` 是代码调用时执行的一次检测，不会自动持续检测；放在 Update 中调用才表现为每帧检测。
- `Ray` 只是“起点 `origin` + 方向 `direction`”的数据结构；`Camera.ScreenPointToRay(Input.mousePosition)` 可把鼠标屏幕坐标转换成从摄像机射向三维世界的射线。`Debug.DrawRay` 只负责在 Scene 视图画调试线，不执行碰撞检测。
- 常用三维检测写法是 `Physics.Raycast(ray, out RaycastHit hit, maxDistance, layerMask, QueryTriggerInteraction.Ignore)`：返回值表示是否命中；`RaycastHit` 可取得 `collider`、`transform`、`point`、`normal`、`distance` 和 `rigidbody`；`maxDistance` 限制距离，`layerMask` 过滤层，`QueryTriggerInteraction` 决定是否检测 Trigger。
- `Physics.Raycast` 只返回最近的一个命中；`Physics.RaycastAll` 返回全部命中但会分配数组且结果顺序不保证按距离排列；Unity 2022 中可使用预先创建的数组配合 `Physics.RaycastNonAlloc` 减少频繁检测产生的 GC，但数组容量不足时结果会被截断。
- `Physics.SphereCast`、`BoxCast`、`CapsuleCast` 是有体积的形状投射，适合角色前方检测、相机防穿墙和宽范围命中；`Physics.OverlapSphere/Box/Capsule` 检测某个区域当前重叠的碰撞体，不是沿方向投射的射线。
- `Physics.OverlapSphere(center, radius, layerMask, queryTriggerInteraction)` 检查当前球形范围内的 Collider；`Physics.OverlapBox(center, halfExtents, orientation, ...)` 检查带旋转的盒形范围，其中 `halfExtents` 是三个轴上的半尺寸而不是完整尺寸；`Physics.OverlapCapsule(point0, point1, radius, ...)` 检查由两个球心端点和半径定义的胶囊范围。
- Overlap 系列没有方向和移动距离，只返回当前与检测体积重叠的 `Collider[]`，不直接提供 `RaycastHit` 的命中点、法线和距离；常用于爆炸伤害、近战攻击范围、拾取范围、角色占位和区域感知。每次调用只检测一次，持续检测需要在合适的更新时机重复调用。
- `OverlapSphere/Box/Capsule` 返回新数组会产生分配；频繁检测可在 Unity 2022 中预先创建 `Collider[]`，使用对应的 `OverlapSphereNonAlloc/OverlapBoxNonAlloc/OverlapCapsuleNonAlloc`，返回值是写入数组的数量。数组太小时结果会截断；同一角色若有多个 Collider 还需要按根对象或目标组件去重。
- 二维物理使用 `Physics2D.Raycast` 并返回 `RaycastHit2D`，只检测 `Collider2D/Rigidbody2D`；三维 `Physics.Raycast` 只检测三维 `Collider/Rigidbody`，两套物理系统互不混用。
- UGUI 的 `GraphicRaycaster.Raycast(PointerEventData, List<RaycastResult>)` 检测 Canvas 中可接收射线的 Graphic；它与 `Physics.Raycast` 的参数和检测对象不同。代码实现的“点击点是否位于多边形内部”的奇偶射线通常只是二维数学计算，也不需要调用 Unity 物理射线 API。
- Animator 的 `Trigger` 是动画状态机的一次性参数，通过 `animator.SetTrigger("参数名")` 推动状态切换；UGUI 的 `EventTrigger` 是事件转接组件；它们都与 Collider 的物理 Trigger 是不同概念。

### 寻路算法与导航

- BFS 是广度优先搜索，使用普通队列；无权图或所有边成本相同时保证最少步数。
- Dijkstra 使用最低实际成本 `G` 的优先队列；权重非负时保证最低总代价。
- A* 使用 `F = G + H`；`G` 是实际累计成本，`H` 是预计剩余成本，`H=0` 时退化为 Dijkstra。
- 四方向网格可以使用“曼哈顿距离 × 最低移动成本”作为启发函数；不高估时 A* 保证最低总代价。
- 已理解 A* 的 `open` 优先队列、`gScore`、过期记录惰性删除、`parent` 路径回溯和方向数组。
- C++ 的 `std::priority_queue` 默认是大根堆，但 CompareState 使用 `a.F() > b.F()` 后会让 F 最小的 State 位于 top，实际作为最小优先队列使用；F 相同时可用 H 等字段打破平局。
- A* 不会只从当前点贪心选择四个方向中 H 最小的一个，而是把所有有希望的候选放入 open，反复取 F 最小者；走回旧节点若不能降低 gScore 会被忽略，因此 gScore 是避免无意义回走和保留更优路径的关键。
- Closed Set 记录已经完成扩展的节点，主要减少重复扩展；当前实现也可以使用 `gScore + 旧记录判断`保证正确并允许重新打开节点。
- 在边权非负、启发函数不高估真实剩余成本，并且按正确规则处理节点和终点时，A* 能保证最低总代价；“最短”指总代价最小，不一定是格子步数最少。
- 已学习 BFS、Dijkstra、A* 的 C++/C# 示例及关系说明；相关文件位于 `Unity算法题/BFS_Dijkstra_AStar/`。
- `NavMeshAgent` 是 Unity 导航组件，`SetDestination` 请求 Unity 在烘焙好的 NavMesh 上规划并移动到目标。
- 已了解 JPS、双向 A*、HPA*、流场寻路、D* Lite、Theta*、Funnel 和 RVO 的适用场景。

### Shader 与渲染基础

- Mesh 保存几何数据；Material 保存 Shader 及其参数；Texture 是供 Material/Shader 使用的图像数据；Shader 决定 GPU 如何绘制。
- 顶点常见数据包括位置、法线、UV、顶点颜色和切线。
- UV 是纹理坐标，不是顶点颜色；纹理颜色由 UV 采样，顶点颜色是独立数据，可以参与混合、遮罩和染色。
- UV 通常由建模软件展开并随 Mesh 导入，也可以在代码中按几何关系生成；顶点保存 UV，三角形内部像素使用插值后的 UV 去纹理中采样。UV 通常使用 0～1 坐标，但也可超出并由纹理 Wrap Mode 决定重复或截断。
- 顶点颜色和纹理颜色差别很大也不一定异常，因为最终颜色如何组合由 Shader 决定；顶点颜色可以被忽略，也可作为整体染色、渐变或遮罩与纹理相乘/混合。
- 法线 Normal 表示表面朝向，切线 Tangent 表示沿 UV 的一个表面方向，副切线 Bitangent 通常可由 Normal 与 Tangent 叉乘并结合符号恢复；三者构成切线空间，是法线贴图计算的重要基础。
- 已理解默认通用 Shader、材质参数配置与自定义 Shader 之间的关系。

### UGUI

- 伪 3D 循环轮播（Cover Flow/Carousel）的核心是给每个 Item 分配圆周角度：用 `x = sin(angle) * radiusX` 计算横向位置，用 `depth = cos(angle)` 表示虚拟 Z 深度，再把 depth 映射成统一的 `localScale`、可选的纵向偏移和透明度；改变总角度偏移即可循环滚动，不一定真正修改 UI 的世界 Z。
- 同一 Canvas 下 UGUI 通常按兄弟节点顺序绘制，后面的兄弟节点显示在上层；轮播应按虚拟 depth 从后到前排序后调用 `SetSiblingIndex`，让最靠前、通常也最大的 Item 最后绘制。教程所谓按 Scale X 排序只是用缩放近似深度，直接保存并按 depth 排序更清楚；缩放应同时设置 X/Y，避免图片变形。
- 轮播 Item 不宜放在会强制重排子物体的 LayoutGroup 下，否则 anchoredPosition 和兄弟顺序可能被布局系统覆盖；排序和 SetSiblingIndex 只需在滚动值改变时执行，小量 Item 每帧排序也可接受。左右两侧可能具有相同缩放，单独按 scale 排序需要额外的稳定顺序或直接按虚拟 depth 处理。
- 已阅读 xLua/C# 伪 3D 滚动图案例：Lua 只负责寻找 Canvas、创建 RectTransform 根节点并挂载 `Scroll3DImage`；C# 负责创建 Item、计算位置和缩放、按 Scale 排序、通过 `SetSiblingIndex` 改变遮挡顺序，并在拖拽结束后循环修改 Order。
- 该教程的 C# 实现实际没有使用圆周 `sin/cos` 或真实 Z 坐标，而是使用 `GetGradient` 分段线性折线计算 X、用 Order 到0/0.5/1的距离线性计算 Scale，再模拟近大远小。代码还依赖项目自定义 `ScrollImage`、`TexManger` 和第三方 DOTween，缺少这些类型不能独立编译。
- 原实现的主要问题包括：Lua 临时对象未声明 local、itemNum可为0、排序比较器不返回0、OnDrag为空、OnEndDrag只取最后一帧delta、offsetX为0仍换位、Wait协程未启动且存在整数除法、Tween开始前已把Scale设为目标值导致缩放动画失效、连续拖拽未清理旧Tween。注释版在保持主流程的同时修正了局部变量、比较器、等待除法、缩放Tween和DOKill等明显问题。
- 已生成 `Unity示例/UGUI/xLua案例/Case5_3D循环滚动图_注释版.lua` 和 `Unity示例/UGUI/xLua案例/Scroll3DImage_原码注释版.cs`，说明两部分调用关系并直接在代码内注释。
- `using DG.Tweening` 引入的是第三方补间动画库 DOTween 的命名空间，不是 Unity 内置 API；它会在指定持续时间内逐帧插值属性。常用快捷扩展包括 Transform 的 `DOMove/DOLocalMove/DORotate/DOScale`、RectTransform 的 `DOAnchorPos/DOSizeDelta`、CanvasGroup 或 Graphic 的 `DOFade`，调用后返回可继续配置的 `Tweener/Tween`。
- DOTween 链式配置常用 `SetEase`、`SetDelay`、`SetLoops`、`SetUpdate(true)`、`OnUpdate`、`OnComplete`；`Tweener` 通常控制一个属性，`Sequence` 通过 `Append` 串行、`Join` 并行、`Insert` 指定时间、`AppendInterval` 等组织多个 Tween。它仍在 Unity 主线程按更新循环推进，不是协程或新线程。
- 同一对象反复开始 Tween 前应保存并 `Kill`，或对目标调用 `DOKill`，否则多个 Tween 可能同时修改同一属性；不要在 `Update` 中无条件每帧创建新 Tween。对象禁用/销毁、页面关闭和对象池回收时也要明确处理 Tween 生命周期；暂停菜单动画可使用独立更新时间，但应理解它会忽略 `Time.timeScale`。
- 导入 DOTween 后需要在 Unity 的 DOTween Utility Panel 中执行 Setup；没有安装并完成模块设置时，`DG.Tweening`、`DOAnchorPos`、`DOScale` 等名称无法解析。DOTween 提供免费版和额外功能的 Pro 版，基础代码 Tween 不要求 Pro。
- `Canvas` 是 UGUI 的根渲染容器，`Canvas Scaler` 用于分辨率适配。
- UGUI `Text` 用于在 Canvas 中显示文字，显示范围由 RectTransform 决定；常用属性包括 Text、Font、Font Size、Font Style、Alignment、Color、Horizontal/Vertical Overflow、Line Spacing、Rich Text 和 Raycast Target。
- 代码修改旧版 Text 使用 `UnityEngine.UI.Text.text`；新项目通常优先使用 TextMeshPro 的 `TextMeshProUGUI/TMP_Text`，代码通过 `using TMPro;` 和 `.text` 修改。
- 旧版 Text 通过 Horizontal Overflow/Vertical Overflow 控制超出矩形后的换行和截断；TextMeshPro 在 Wrapping & Overflow 中控制 Word Wrapping 和 Overflow。关闭 Word Wrapping 可避免自动换行，但文字是否继续显示还取决于 Overflow、RectTransform 宽度和 Auto Size。
- 纯展示文字一般关闭 `Raycast Target`，避免阻挡后方 Button 等 UI；中文显示需要所用字体或 TMP Font Asset 包含对应汉字。
- UGUI `Image` 使用 Sprite 作为 Source Image；普通图片需要在 Import Settings 中设置 `Texture Type = Sprite (2D and UI)`。`Image` 使用 Sprite，`RawImage` 则可以直接显示 Texture。
- `RawImage` 直接显示 Texture，不要求转换为 Sprite；常用于 RenderTexture 摄像机画面、小地图、VideoPlayer 视频画面、网络下载的 Texture2D 和需要操作 UV Rect 的图片。
- RawImage 常用属性包括 Texture、Color、Material、Raycast Target 和 UV Rect；默认 UV Rect 为 `(0,0,1,1)`。它不提供 Image 的 Sliced、Tiled、Filled 和九宫格功能，普通图标和按钮背景仍优先使用 Image。
- `Sprite Atlas`（精灵图集）把多个 Sprite 的像素打包到较少的 Atlas Texture 中，使原本使用不同贴图的 UI 有机会共享纹理、减少纹理切换和 DrawCall；原始 Sprite 资源和引用方式仍然保留，Image 通常继续引用原 Sprite 即可。
- “Canvas 把所有 UI 合并成一个 Mesh”是不准确的简化说法：UGUI 会生成各 Graphic 的几何并尝试把渲染状态兼容、顺序连续的元素合批。共享图集只是条件之一；不同 Material/Shader、Mask/Stencil、Canvas、纹理以及被不兼容元素打断的层级顺序仍会拆分 DrawCall，因此图集不能保证一个 Canvas 只有一个 DrawCall。
- Unity 2022.2 以后新项目默认使用 `Sprite Atlas V2 - Enabled`；旧教程中的 `Always Enabled` 指 Sprite Atlas V1/旧模式。可在 `Edit > Project Settings > Editor > Sprite Packer > Mode` 检查，Unity 2022 LTS 通常使用 `Sprite Atlas V2 - Enabled`，V2 Enabled For Builds 则只在构建 Player/AssetBundle/Addressables 时打包。
- 创建流程：`Assets > Create > 2D > Sprite Atlas` → 在 `Objects for Packing` 添加 Sprite、Texture2D 或文件夹 → 保持普通项目的 `Include in Build` 开启 → 使用 `Pack Preview` 查看打包结果 → 在平台设置中配置 Max Texture Size、Format 和 Compression。
- 图集的 Packing Settings 可控制 Padding、Rotation、Tight Packing；UI 常使用足够 Padding 防止采样串色，并根据九宫格/Tiled、自定义 Shader 等实际效果决定是否使用 Tight Packing 或 Rotation。
- Atlas 不是越大越好：场景使用其中一个 Sprite 时可能加载整个图集纹理，应按共同使用场景拆分，例如 CommonUI、Login、Battle、Bag，而不是把全项目图片塞进一张超大图；同一个 Sprite 也应避免同时被多个启用且设置冲突的 Atlas 收录。
- Sprite Atlas 主要服务于 SpriteRenderer 和 UGUI Image；RawImage 直接使用 Texture，通常不会因为把 Sprite 加入 Atlas 就自动获得同样的合批效果。图集效果应通过 Game 视图 Stats、Frame Debugger 或 Profiler 实测 DrawCall/Batch，而不是只看资源是否打包成功。
- 自定义圆形头像可继承 `UnityEngine.UI.Image` 并重写 `OnPopulateMesh(VertexHelper)`：先 Clear 默认矩形网格，再添加圆心、若干圆周顶点，并用 AddTriangle 组成三角扇；段数越多越圆，但顶点和三角形也越多。
- `DataUtility.GetOuterUV(overrideSprite)` 可取得 Sprite 在原纹理/Atlas 中的 `(minX,minY,maxX,maxY)`；UV中心必须使用 `min + (max-min)/2`。原示例的 `(uvWidth + uv.x)/2` 在Atlas区域min不为0时计算错误。
- CircleImage 必须给继承自 Image 的 sprite 属性赋真正头像才能显示纹理；Color.white 表示不额外染色。只重写 OnPopulateMesh 只改变视觉网格，GraphicRaycaster 默认仍按 RectTransform 矩形检测，圆形点击区域还需要重写 `IsRaycastLocationValid`。
- 圆形点击判断：先用 `RectTransformUtility.ScreenPointToLocalPointInRectangle` 将屏幕点击坐标转换到 UI 局部坐标，再判断 `(点击点 - 圆心).sqrMagnitude <= 半径 * 半径`；使用距离平方可以避免开平方。半径通常取 `Mathf.Min(rect.width, rect.height) * 0.5f`。
- 任意多边形点击判断可使用射线奇偶规则：从点击点向任意方向发射一条单向、延伸到无限远的射线，统计它与多边形边界的有效交点数；奇数表示点在内部，偶数表示点在外部。教程通常选择向右只是因为水平射线容易计算，也可以朝 Transform 中心方向发射，但必须穿过中心后继续延伸到无限远。
- 射线与双向无限直线不同：射线只有从点击点出发的一个方向，可以使用奇偶规则；双向直线可能在点位于内部和外部时都产生两个交点，不能直接据此判断。射线经过顶点、恰好沿边或点击点位于边界时需要额外处理，避免重复计算交点。
- UGUI 多边形点击通常仍由 EventSystem 和 `GraphicRaycaster.Raycast` 发起整体 UI 检测，但 `GraphicRaycaster` 本身不负责计算任意多边形轮廓；自定义 `Image` 应通过 `IsRaycastLocationValid` 等射线过滤逻辑，把屏幕点转换成局部坐标后执行点在多边形内的数学判断。流程是“GraphicRaycaster 找到候选 UI → 自定义过滤方法判断精确轮廓 → 决定是否命中”。
- 如果场景中的多边形已经使用 `PolygonCollider2D`，可以把屏幕点转换成世界坐标后使用 `polygonCollider.OverlapPoint(worldPoint)` 或 `Physics2D.OverlapPoint` 判断点是否位于碰撞体内；这属于 2D 物理查询。`Physics2D.Raycast` 主要检测一条世界射线路径上命中的 `Collider2D`，通常不用于实现 UGUI 多边形的奇偶交点算法，也不能简单依靠它对同一个 PolygonCollider2D 返回所有边界交点。
- 若从点击点朝多边形 Transform 中心调用 `Physics2D.Raycast`，外部点的射线会在进入多边形时命中，内部点的射线也会因为起点已经位于 Collider2D 内而命中，因此仅判断 `hit.collider != null` 无法区分内外；RaycastAll 返回的是命中的碰撞体结果，也不能当成同一多边形的“进入、离开”全部边界交点来套用奇偶规则。已有 Collider2D 时，点包含判断应优先使用 `Collider2D.OverlapPoint`；完全没有 Collider2D 时，Physics2D 射线没有物理形状可命中，只能自己做几何判断或先创建碰撞体。
- `PolygonCollider2D` 是 Unity 2D 物理组件，用一个或多个闭合多边形路径定义碰撞区域；路径点保存在物体局部坐标中，查询时 Unity 会结合 Transform 转换。`polygonCollider.OverlapPoint(worldPoint)` 只检查这个已知 Collider 是否包含指定世界点；`Physics2D.OverlapPoint(worldPoint, layerMask)` 会在整个 2D 物理世界搜索该点处符合 LayerMask 的 Collider2D，并返回一个结果或 `null`，需要全部结果时使用相应的 All/缓冲区查询。
- 典型 2D 点击检测先用 `Camera.ScreenToWorldPoint(Input.mousePosition)` 把屏幕坐标转换成世界坐标；赋给 `Vector2` 会舍弃 z，适用于常见的正交相机 XY 平面。若相机倾斜、使用透视投影或目标不在默认平面，应改用摄像机射线与目标平面求交，避免世界点错误。
- 不使用 `PolygonCollider2D` 时，可以自行保存局部多边形顶点：先把点击世界点通过 `Transform.InverseTransformPoint` 转成同一局部坐标，再逐边判断是否跨过点击点水平线，计算交点X；右侧有效交点每出现一次就翻转 inside 状态，最终为 true 表示奇数次、点在内部。额外使用叉积与点积判断点是否恰好位于边界上。
- 已生成 `Unity示例/几何检测/PointInPolygonExample.cs`，包含完整的屏幕点转换、局部坐标转换、凹/凸简单多边形奇偶判断、边界线段判断和 Gizmos 轮廓显示。
- `Image.sprite` 保存基础 Source Image；`Image.overrideSprite` 用于临时覆盖显示，读取时若已设置覆盖图就返回覆盖图，否则回退返回 sprite。CircleImage 中的 `Sprite activeSprite = overrideSprite` 等价于读取 `this.overrideSprite`，用于取得当前真正显示的 Sprite 并计算其 Atlas UV；将 overrideSprite 设为 null 可恢复显示基础 sprite。
- 已生成 `Unity示例/UGUI/xLua案例/Case2_圆形图片_注释版.lua` 和 `Unity示例/UGUI/xLua案例/CircleImage_注释修正版.cs`，直接在代码中说明 xLua 动态创建组件、VertexHelper、UIVertex、三角扇、Atlas UV 和圆形 Raycast 判断。
- 已阅读技能 CD 自定义网格案例：Lua 用 `percent += Time.deltaTime / 5` 生成约5秒的0～1循环进度，并在每次变化后调用 `SetVerticesDirty`；该方法只标记顶点脏，实际由后续 Canvas 重建调用 OnPopulateMesh，并不是立即直接调用 Rebuild。
- 圆形图片版与技能 CD 版的底层结构基本相同：都继承 `Image`、重写 `OnPopulateMesh`、生成“圆心 + 圆周顶点 + 三角扇索引”并计算 Sprite UV。技能 CD 版主要增加 `percent`、按分段修改顶点颜色，以及由 Lua 持续调用 `SetVerticesDirty()` 触发网格更新；它不是另一套绘制原理。
- 已按原案例结构修改 `Unity示例/UGUI/xLua案例/CircleImage_技能CD_修正版.cs`：只生成一层圆形三角扇，圆心在循环外添加一次，循环中只添加并按 `percent` 改变圆周顶点颜色，所有三角形共用0号圆心；同时保留 Atlas UV、非正方形尺寸和圆形点击区域修正。单个共享圆心只能保存一种颜色，因此不同圆周颜色会与圆心颜色产生插值，这是该结构本身的限制。
- 对于常见的“正常技能图标上覆盖灰色区域，灰色扇形随冷却旋转缩小并露出底图”效果，应使用上下两个 `Image`：底层显示正常图标，上层使用统一灰色并设置 `Type = Filled`、`Fill Method = Radial 360`，冷却时让 `fillAmount` 从 `1` 递减到 `0`。这种统一颜色的遮罩只需要一个圆心，通常无需自定义 `OnPopulateMesh`；此前按扇形复制圆心的方案只适用于在同一网格内让不同扇形保存不同顶点颜色。
- 原技能 CD CircleImage 存在多处问题：Runtime脚本引用UnityEditor、同名类冲突、Atlas UV中心丢失min坐标、Pivot坐标未乘Rect尺寸、Y中心重复相加、未使用readPos、强制重置localScale、只用width算半径、空Rect除零、顶点颜色插值造成灰色到原色渐变，并且只重写网格后点击区域仍默认是矩形。
- 已生成 `Unity示例/UGUI/xLua案例/Case3_技能CD_原码注释版.lua` 与 `Unity示例/UGUI/xLua案例/CircleImage_技能CD_原码注释版.cs`，按照偏好在原代码对应行直接解释percent、Time.deltaTime、SetVerticesDirty、三角扇颜色和已发现问题。
- `Button` 是 UGUI 的可点击交互组件，本身通常不负责绘制外观，而是配合当前物体上的 `Image` 等 Graphic 显示按钮背景；它继承自 `Selectable`。
- Button 的 `Interactable` 控制能否交互；`Transition` 控制 Normal、Highlighted、Pressed、Selected、Disabled 等状态的视觉切换；常用模式包括 Color Tint、Sprite Swap、Animation 和 None。
- Button 的 `Target Graphic` 指定状态变化作用到哪个 Graphic，通常是按钮背景 Image；`Navigation` 用于键盘和手柄焦点切换；`On Click()` 在一次有效的按下并松开后执行注册的方法。
- 代码监听点击可使用 `button.onClick.AddListener(OnButtonClick)`，并在需要时用 `RemoveListener` 移除；不要在 `Update` 中反复添加监听。纯展示的子 Text/Image 通常关闭 Raycast Target，按钮整体交给 Button 接收点击。
- `Toggle` 是带布尔选中状态的 UGUI 交互组件，常用于复选框、设置开关和单选项；`isOn` 表示当前是否选中，`SetIsOnWithoutNotify` 可以修改状态但不触发值改变事件。
- Toggle 的 `Target Graphic` 通常是背景 Image，`Graphic` 通常是表示勾选状态的 Checkmark Image；`On Value Changed(bool)` 在状态改变时传出新的布尔值。
- 多个 Toggle 加入同一个 `Toggle Group` 后可实现单选效果；`Allow Switch Off` 决定是否允许组内所有 Toggle 都不选中。Toggle Group 负责互斥，不负责自动排列子物体。
- Toggle Group 通常挂在多个 Toggle 的共同父物体上，但不强制必须是父物体；关键是把同一个 ToggleGroup 组件引用赋给每个 Toggle 的 `Group` 属性，这些 Toggle 才会注册到同一组并互斥。
- 代码监听 Toggle 可使用 `toggle.onValueChanged.AddListener(OnToggleChanged)`，并在禁用或销毁时移除对应监听；初始化界面又不希望触发业务逻辑时使用 `SetIsOnWithoutNotify`。
- 已编写完整的 `Unity示例/UGUI/基础控件/ToggleIsOnExample.cs`：演示 `isOn` 的读取与修改、`OnValueChanged(bool)` 监听、`SetIsOnWithoutNotify` 初始化、PlayerPrefs 保存状态，以及在 OnEnable/OnDisable 中成对添加和移除监听。
- Toggle 并不是所有绑定函数都必须带 `bool`；但使用 `toggle.onValueChanged.AddListener(Method)` 直接注册方法时，由于该事件是 `UnityEvent<bool>`，方法签名必须能接收一个 bool，例如 `void Method(bool isOn)`。如果不关心状态，可以使用 Lambda 接收并忽略参数，再调用无参方法。
- `Slider` 是用于选择数值的 UGUI 组件，常用于音量、亮度、灵敏度、血条和加载进度；默认结构包含 Background、Fill Area/Fill、Handle Slide Area/Handle。
- Slider 的 `Min Value`、`Max Value` 和 `Value` 分别表示最小值、最大值和当前值；`Whole Numbers` 限制为整数；`Direction` 决定数值增长方向；`Fill Rect` 和 `Handle Rect` 分别指定填充图与滑块手柄。
- `Slider.onValueChanged` 是 `UnityEvent<float>`，使用 `AddListener(Method)` 直接绑定的方法需要一个 float 形参，例如 `void Method(float value)`；设置 `slider.value` 会触发事件，初始化但不想触发事件时使用 `SetValueWithoutNotify`。
- `Slider.normalizedValue` 把当前值换算到 0～1，适合处理百分比；只展示进度而不允许用户拖动时，可以关闭 Interactable 或使用 Image 的 Filled 模式。
- Unity 2022 中的 `Scroll View` 不是一个独立组件，而是创建 UI 时自动生成的一套滚动视图层级；根物体上的 `ScrollRect` 才是控制拖拽、滚轮、惯性、回弹和 Content 移动的核心组件。
- Scroll View 的典型结构为：根物体 Scroll View（ScrollRect）→ Viewport（RectMask2D 裁剪）→ Content（实际内容），并可包含水平或垂直 Scrollbar；ScrollRect 通过 Inspector 引用 Viewport、Content 和可选的 Scrollbar。
- `Scrollbar` 是独立的滚动条组件，包含 Handle，可单独表示 0～1 的位置，也可与 ScrollRect 关联；它不是 Scroll View 的核心，删除滚动条后仍可通过鼠标拖拽或滚轮滚动。
- Slider 用来让用户选择一个具体数值；Scrollbar 主要表示可滚动内容的当前位置和可见比例，其中 `Value` 表示位置，`Size` 通常反映 Viewport 相对整个 Content 的可见比例。
- Scrollbar 的外观可以完全自定义：根物体或 Background 上的 Image 作为轨道，Handle 上的 Image 作为滑块；可修改 Source Image、Color、Material、RectTransform 尺寸，并推荐使用 Sliced 九宫格 Sprite 制作可伸缩圆角样式。
- Scrollbar 的 `Target Graphic` 和 `Transition` 可控制 Handle 在 Normal、Highlighted、Pressed、Disabled 状态下的颜色、Sprite 或动画；横向滚动条的高度、纵向滚动条的宽度通常通过根物体 RectTransform 调整。
- Scrollbar 与 ScrollRect 绑定时，ScrollRect 会根据 Viewport 与 Content 的比例自动更新 Handle 在滚动方向上的 `Size`，因此通常只自定义厚度和图片，不要依赖手动固定 Handle 长度；ScrollRect 还可设置 Permanent、Auto Hide、Auto Hide And Expand Viewport 等显示方式。

#### ScrollRect 属性详解（Unity 2022）

- `Content`：真正被 ScrollRect 移动的 RectTransform，通常位于 Viewport 下方；列表项放在 Content 内。Content 必须在滚动方向上大于 Viewport 才有明显滚动空间。
- `Horizontal / Vertical`：分别允许水平和垂直移动；只做竖向列表时通常关闭 Horizontal，只保留 Vertical。
- `Movement Type`：Unrestricted 不限制 Content 越界；Elastic 允许临时越界并回弹；Clamped 把 Content 限制在 Viewport 边界内。`Elasticity` 只在 Elastic 下显示，越大通常回弹越柔和、耗时越长。
- `Inertia`：松开指针后是否根据当前速度继续滑动；`Deceleration Rate` 是惯性速度的保留率，0 很快停止，越接近 1 滑行越久，1 基本不衰减。
- `Scroll Sensitivity`：鼠标滚轮或触控板每次输入推动 Content 的幅度，不是拖拽速度设置。
- `Viewport`：可视窗口的 RectTransform，通常带 RectMask2D，用来裁剪 Content 超出窗口的部分；它和 Content 承担的职责不同。
- `Horizontal / Vertical Scrollbar`：可选的 Scrollbar 引用；ScrollRect 会同步其 Value 和 Size，没有 Scrollbar 也能拖拽或滚轮滚动。
- `Scrollbar Visibility`：Permanent 始终显示；Auto Hide 在内容无需滚动时隐藏；Auto Hide And Expand Viewport 隐藏时还会扩展 Viewport 使用原本被滚动条占据的空间。`Spacing` 控制 Scrollbar 与 Viewport 的间距。
- `On Value Changed(Vector2)`：滚动位置变化事件，传入标准化位置；通常 x=0/1 表示最左/最右，y=0/1 表示最下/最上。代码直接监听时回调需要一个 Vector2 形参。
- 代码中可使用 `horizontalNormalizedPosition`、`verticalNormalizedPosition`、`normalizedPosition` 和 `velocity` 读取或控制位置与速度；常见竖向列表中设置 `verticalNormalizedPosition = 1` 回到顶部，设置为 0 到底部。

#### UGUI EventSystem 与 UI 事件（Unity 2022）

- 用户通过鼠标、触摸、键盘或手柄产生的 UGUI 交互事件依赖场景中的 `EventSystem`；通常一个场景只保留一个。代码直接调用普通方法或 `button.onClick.Invoke()` 不属于输入检测，因此不要求必须经过 EventSystem。
- EventSystem 是事件协调和分发中心，输入由 `Standalone Input Module`（旧输入系统）或 `Input System UI Input Module`（新 Input System）读取；Canvas 上的 `Graphic Raycaster` 判断指针命中了哪些 UI Graphic。
- 典型流程：输入模块读取输入 → EventSystem 组织 PointerEventData 等事件数据 → GraphicRaycaster 射线检测 UI → 找到命中的目标及其父级事件处理器 → 调用对应接口方法或 Button、Toggle 等封装后的 UnityEvent。
- UI 要能被指针检测，通常需要处于有效 Canvas 下、Canvas 有 GraphicRaycaster、场景有 EventSystem，并且目标 Graphic 的 Raycast Target 开启；CanvasGroup 的 Blocks Raycasts、Interactable 以及上层遮挡也会影响交互。
- 常用指针接口包括 `IPointerEnterHandler`、`IPointerExitHandler`、`IPointerDownHandler`、`IPointerUpHandler`、`IPointerClickHandler`；拖拽接口包括 `IBeginDragHandler`、`IDragHandler`、`IEndDragHandler`，另有 `IScrollHandler`。
- 键盘和手柄导航常用事件包括 Select、Deselect、Move、Submit、Cancel；EventSystem 使用 `currentSelectedGameObject` 保存当前选中的 UI 对象。
- UI 事件接口与方法名必须准确对应：`IInitializePotentialDragHandler.OnInitializePotentialDrag`、`ISubmitHandler.OnSubmit`、`ICancelHandler.OnCancel`；不存在 `InitializePointialDragHandler`、`IsubmitHandler` 或 `ICancelHandle` 这些类型。
- Pointer、Drag、Drop、Scroll 相关方法通常接收 `PointerEventData`；Select、Deselect、UpdateSelected、Submit、Cancel 接收 `BaseEventData`；Move 接收 `AxisEventData`，可通过 `moveDir` 获取 Left/Right/Up/Down。
- `OnInitializePotentialDrag` 在按下并准备可能拖拽时调用，此时尚未形成可靠拖动方向，但方法仍能取得 PointerEventData；`OnBeginDrag` 在超过拖拽阈值、正式开始拖动时调用，`OnDrag` 持续处理移动，`OnEndDrag` 通知被拖物结束。
- Drop 与 EndDrag 分工不同：被拖动物通常实现 BeginDrag/Drag/EndDrag，鼠标松开位置下方的接收目标实现 IDropHandler；释放时目标的 OnDrop 处理“收到什么”，被拖物的 OnEndDrag 处理“拖动结束和复位”，不能简单用一个代替另一个。
- `IPointerClickHandler` 不是任意 Down 加 Up：通常要求按下和释放构成同一次有效点击且没有被拖拽等条件取消；PointerUp 通常发给本次按下时记录的对象，即使释放位置已移出也可能收到 Up。
- Select、Deselect、UpdateSelected、Move、Submit、Cancel 并非语法上只允许 Selectable；它们发给 EventSystem 的当前选中对象，Selectable 只是最常见的使用者，也可通过 `EventSystem.SetSelectedGameObject` 选中其他实现对应接口的对象。
- Move、Submit、Cancel 的实际按键取决于旧输入模块或新 Input System 的映射；不能固定理解为 WASD、Enter 或 Esc。Scroll 只在收到滚轮/滚动输入时调用，不会在没有输入时每帧持续调用。
- UGUI 不会从物理层面自动阻止三维射线；防止“点击 UI 时同时点到场景物体”的常见做法是先执行 UI 射线，命中后跳过场景射线。简单场景可使用 `EventSystem.current.IsPointerOverGameObject()`，但场景同时存在 PhysicsRaycaster 等其他 EventSystem 射线器时，它可能表示指针位于任意 EventSystem 对象之上，不一定只代表 UGUI；需要严格区分时可显式使用 GraphicRaycaster。
- UI 射线能否命中仍依赖 EventSystem、输入模块、Canvas 的 GraphicRaycaster、Graphic 的 Raycast Target 和 CanvasGroup Blocks Raycasts；透明但 Raycast Target 开启的 Image 也可作为点击阻挡区域。
- xLua 中 `CS.UnityEngine` 用于访问 C# 类型；C# 静态方法通常用点调用，例如 `Input.GetMouseButtonDown(0)`，实例方法常用冒号调用。Lua 临时变量应使用 `local`，避免 `checkUtil`、`res`、`material` 意外污染全局环境。
- 已阅读“UI 遮挡时点击场景 Cube 不生效”的 xLua/C# 示例：Lua Update 检测左键 → C# GraphicRaycaster 检查 UI → C# PhysicsRaycaster 检查三维对象 → Lua 切换 Cube 材质颜色。`CheckIsClickUI` 继承项目自定义的 `UnitySingleton<T>`，不是 Unity 内置单例。
- 该 C# 示例每次调用都执行 FindObjectOfType、创建 PointerEventData 和 List，会产生查找与分配开销；并且只取一个 GraphicRaycaster/PhysicsRaycaster。`isClickObject` 仅判断 results.Count 是否大于 0，意味着命中任意 Collider 都会通过，并未确认目标就是 Cube。
- GraphicRaycaster 与 PhysicsRaycaster 的调用代码相似，是因为二者都继承 BaseRaycaster，并统一实现 `Raycast(PointerEventData, List<RaycastResult>)`；区别在内部检测系统：GraphicRaycaster 检查所属 Canvas 中 Raycast Target 开启的 UI Graphic/RectTransform，PhysicsRaycaster 使用所在 Camera 生成世界射线并检查三维 Collider、Layer 和 Mask。
- 同一屏幕位置上的 UI 与三维物体可以分别被两种 Raycaster 同时命中；防点击穿透案例通过“先调用 UI Raycast，命中就 return”规定 UI 优先级，而不是 UI 射线天然消除物理射线。
- 已生成逐段笔记 `Unity示例/UGUI/xLua案例/xLua_UI防点击穿透详解.md`，补充 xLua 模块导出、CS 类型桥接、点/冒号调用、动态创建 RectTransform/Image、UI 与物理两套射线、PointerEvent 判断、Lua 变量作用域、材质实例及原代码缺陷。
- 已生成 `Unity示例/UGUI/xLua案例/Case1_UI防点击穿透_注释版.lua`，按照偏好的学习方式把说明直接写入代码，并在不改变案例主流程的前提下修正静态 Input 调用、Lua 全局变量、UI RectTransform 初始化和组件缓存等明显问题。
- 已生成 `Unity示例/UGUI/xLua案例/CheckIsClickUI_注释版.cs`，将 GraphicRaycaster、PhysicsRaycaster、PointerEventData、RaycastResult 及原实现的性能和目标判断问题直接标注在 C# 代码中。
- 实现 `UnityEngine.EventSystems` 中的事件接口适合编写可复用脚本；`EventTrigger` 可在 Inspector 快速配置多种事件，适合简单场景。Button、Toggle、Slider 等组件已经在内部处理底层事件，并对外提供 OnClick、OnValueChanged 等 UnityEvent。
- `EventSystem` 与 `UnityEvent` 不是一个概念：前者负责读取/路由用户输入，后者是可在 Inspector 或代码中注册回调的事件容器。

#### EventTrigger 详解（Unity 2022）

- `EventTrigger` 是 UGUI 提供的通用事件转接组件：它接收 EventSystem 分发的底层事件，并把每种事件暴露成 Inspector 中可绑定方法的 UnityEvent 列表；它不会代替 EventSystem、输入模块或 Canvas 的 GraphicRaycaster。
- EventTrigger 本身以及 Pointer Enter、Pointer Exit、Pointer Down、Pointer Up、Pointer Click 等 EventTriggerType 都是 Unity UGUI 内置内容，不需要自行编写检测逻辑；开发者只需绑定现有公开方法或编写事件发生后要执行的业务回调。
- Inspector 使用步骤：给可射线命中的 UI 添加 Event Trigger → Add New Event Type 选择事件 → 点击该事件下的 `+` → 拖入目标对象 → 选择公开方法；一个事件可以按列表顺序调用多个方法，同一个物体也可以添加多种事件。
- 常用类型：Pointer Enter/Exit 表示进入离开；Pointer Down/Up 表示按下松开；Pointer Click 表示有效点击；Begin Drag/Drag/End Drag 表示拖拽阶段；Drop 表示接收放下；Scroll 表示滚轮；Select/Deselect、Move、Submit、Cancel 用于键盘和手柄导航。
- EventTrigger 的动态回调参数是 `BaseEventData`；指针、滚轮和拖拽事件实际通常可转换为 `PointerEventData`，从中读取 position、button、delta、scrollDelta、pointerId 等。若不需要事件数据，也可在 Inspector 绑定公开无参方法。
- EventTrigger 自身不提供可射线命中的图形；UI 物体通常仍需要 Image/Text 等 Graphic 且 Raycast Target 开启。空白点击区域可使用透明 Image（Alpha 为 0、Raycast Target 开启）。
- EventTrigger 实现了多种事件处理接口，因此挂载后可能使 EventSystem 在该层找到处理器并停止继续向父级查找，即使某种事件没有配置回调也可能影响父物体接收；嵌套 UI 使用时要特别检查父子事件冲突。
- EventTrigger 适合原型、少量 Inspector 配置和无需复用的交互；逻辑较多、需要类型安全、复用或明确控制父子关系时，优先实现 `IPointerClickHandler` 等具体接口。Button、Toggle 等现成控件仍应优先使用其 OnClick/OnValueChanged。
- 代码可通过创建 `EventTrigger.Entry`、设置 `eventID` 并给 `callback` 添加 `BaseEventData` 监听来注册事件；避免在 Update 或每次 OnEnable 中无清理地反复添加 Entry，否则会重复执行。

#### Image、RectTransform、Canvas 适配与自动布局

- Image 的常用属性：Source Image 指定 Sprite；Color 与原图颜色相乘并控制透明度；Material 可指定 UI 材质；Raycast Target 决定是否参与 UI 射线；Maskable 决定是否受 Mask/RectMask2D 裁剪；RectTransform 决定显示位置和区域。
- 代码中常通过 `UnityEngine.UI.Image` 修改 `.sprite`、`.color`、`.fillAmount`、`.enabled`，并可调用 `SetNativeSize()` 使用 Sprite 原始尺寸。
- Unity 2022 的 Image Type：
  - `Simple`：整张 Sprite 缩放到 RectTransform，可用 Preserve Aspect 保持比例或 Set Native Size 使用原始尺寸。
  - `Sliced`：使用 Sprite Editor 设置的 Border 进行九宫格缩放；四角保持不变，边缘只沿一个方向拉伸，中心区域拉伸。
  - `Tiled`：使用重复平铺而不是把图案整体拉长，适合重复纹理和边框背景。
  - `Filled`：通过 Fill Amount 显示部分图片，支持 Horizontal、Vertical、Radial 90/180/360，常用于技能冷却和进度效果。
- RectTransform 锚点（Anchor）决定 UI 的位置或边缘跟随父物体的哪个位置：中心 `(0.5,0.5)`、左下 `(0,0)`、右上 `(1,1)`。
- `Anchor Min == Anchor Max` 时是点锚定，常用于固定在中心、四角或某一边；两者不相等时形成锚点区域，可让宽度和高度随父物体拉伸。
- `Pivot` 是 UI 自身内部的轴心，影响定位基准、旋转和缩放，不等于 Anchor。
- 常用适配：右上按钮使用右上 Anchor 和 Pivot；全屏面板使用四向 Stretch 且四边偏移为 0；底部栏使用横向 Stretch 和固定高度。
- Anchor Presets 中，按住 `Shift` 可同时设置 Pivot，按住 `Alt` 可同时设置位置和尺寸；调整锚点后仍需检查边距。
- Canvas Scaler 的三种 `UI Scale Mode`：
  - `Constant Pixel Size`：UI 保持固定像素尺寸，不随分辨率自动缩放。
  - `Scale With Screen Size`：以 Reference Resolution 为设计基准，普通游戏 UI 最常用。
  - `Constant Physical Size`：尝试按照毫米、厘米等物理尺寸显示，依赖设备 DPI，实际项目较少使用。
- 个人项目约定：制作菜单、设置页、背包、HUD 等普通屏幕 UI 时，Canvas Scaler 默认优先设置为 `Scale With Screen Size`，再配置 Reference Resolution、Match 和 Anchor。
- `Scale With Screen Size` 中的 `Match Width Or Height`：`0` 偏向匹配宽度，`1` 偏向匹配高度，`0.5` 同时折中。`0.5` 是常用的初始值，但不是固定标准；横屏超宽适配经常更偏向高度，竖屏超高适配经常更偏向宽度，最终需要结合 Anchor 和目标设备测试。
- Canvas 的三种 Render Mode：
  - `Screen Space - Overlay`：不需要摄像机，直接覆盖在屏幕上，适合设置页、菜单和 HUD。
  - `Screen Space - Camera`：由指定摄像机渲染，需要设置 Render Camera 和 Plane Distance。
  - `World Space`：Canvas 是三维场景物体，适合角色头顶血条、场景面板和 VR/AR UI。
- 普通设置页面通常优先选择 `Screen Space - Overlay`。
- 区分世界空间UI朝向的两种方案：本次示例1/2根据UI与摄像机的位置差（及反向）对准摄像机这个点，3/4根据摄像机朝向（及反向）跟随观看方向。UI位置和up方向固定时，摄像机原地改变观看方向：1/2的UI世界朝向不变，3/4随朝向变化；2与1反向，4与3反向。该结论不表示UI在屏幕中的位置不变，也不涵盖额外使用camera.up等旋转输入的情况。
- 对照截图明确名称：1为LookAt（看位置），3为CameraForward（跟方向）。左侧两个UI的forward分别指向摄像机，不一定平行；右侧两个UI的forward都与摄像机forward同向。示意箭头表示Transform.forward，不代表UI文字正面；CameraForward是方案名称，不是独立Unity组件/API。
- `Raycast Target` 决定 Image、Text 等 Graphic 是否参与 UI 射线检测；纯展示元素通常可以关闭。
- 重叠的多个 UI 不会因为都勾选 Raycast Target 就自动同时收到点击；通常让 Button 统一接收，再通过 `onClick` 通知多个对象。
- 已学习设置页面和滚动列表的基本结构：`ScrollRect + Viewport/RectMask2D + Content + Vertical Layout Group + Content Size Fitter`。
- `ScrollRect` 真正负责移动 Content，Scrollbar 是控制方式之一，RectMask2D 负责裁剪超出 Viewport 的内容。
- UGUI 三种常用自动布局组件：`Horizontal Layout Group` 横向排列子物体、`Vertical Layout Group` 纵向排列子物体、`Grid Layout Group` 按固定单元格排列子物体。
- Layout Group 常用参数包括 Padding、Spacing、Child Alignment；Horizontal/Vertical Layout Group 还可通过 Child Control Size、Child Force Expand 和子物体 Layout Element 控制尺寸。
- `Grid Layout Group` 使用统一的 Cell Size，关键参数包括 Spacing、Start Corner、Start Axis、Child Alignment 和 Constraint；竖向滚动的背包列表通常使用 `Fixed Column Count`。
- Layout Group 负责排列子物体，`Content Size Fitter` 负责根据布局结果调整当前物体自身尺寸；垂直滚动网格常用“Grid Layout Group + Fixed Column Count + Content Size Fitter 的 Vertical Preferred Size”。
- `Grid Layout Group` 的 Cell Size 控制的是每个子 Item，并会计算布局所需的 Preferred Size，但不会主动把 Content 自己的 RectTransform 高度改大；`Content Size Fitter` 读取这个 Preferred Size，再修改 Content 自身宽高，使 ScrollRect 获得正确的可滚动范围。

### Unity Version Control 与 Unity Cloud

- Unity Version Control（原 Plastic SCM）是版本管理工具，不是游戏引擎。
- UVCS Workspace 是云端 Repository 的本地副本，可以通过 Unity Hub 的 `Add from repository` 或桌面客户端创建。
- Unity Cloud Project 与 UVCS Repository 不是同一个概念；需要在 Repository 中看到 `Assets`、`Packages`、`ProjectSettings` 才说明项目文件已上传。
- UVCS/Git 同步的不只是 C# 代码，还可以同步所有被版本管理的场景、Prefab、材质、模型、贴图、音频和 ProjectSettings；通常不提交 Library、Temp、Logs 等本地生成目录。
- Unity 中 `Ctrl+S` 只保存到本地；必须在 Pending Changes 中执行 `Check in Changes` 才会上传云端。
- 其他设备通过 Incoming Changes/Update Workspace 或重新创建 Workspace 获取最新内容。
- Unity 项目常见共享方式包括 Git（常配合 Git LFS 管理大型二进制资源）、Unity Version Control，以及手动压缩/云盘传输；正式团队应优先使用版本管理而不是反复传压缩包。
- Chaos Kitchen的2022.3升级副本已确认 `ProjectSettings.asset` 中 `cloudProjectId`、`projectName`、`organizationId` 均为空，根目录也没有 `.plastic`，说明本地副本已经与原Unity Cloud/UVCS工作区断开。Hub仍显示“Connect to source control”通常是旧项目列表缓存或用户再次点击了连接入口，不代表本地仍然连接；可从Hub项目列表移除该条目（不会删除磁盘文件）后重新Add project from disk刷新。
- `com.unity.collab-proxy`/Version Control Package只是Unity编辑器中的版本控制集成包，包存在不等于项目已经连接云仓库；当前不使用UVCS时可以在Package Manager移除，但它不会影响HybridCLR、游戏运行或本地构建。
- 如果目标是把升级副本连接到新的远程UVCS仓库，Hub流程必须分两步：先在项目三点菜单中选择 `Connect to Unity Cloud`，选择自己有权限的Organization并新建/选择Cloud Project；成功后再次打开三点菜单选择 `Use source control`，选择Unity Version Control和同一Organization，再创建远程Repository/Workspace。
- Unity Console提示“Unity project连接的Cloud Project与UVCS repository所属项目不一致”时，不能只把二者重命名为相同文字，因为系统实际比较的是Cloud Project ID。应先确定哪个Cloud Project作为最终归属：可以把Editor重新关联到仓库所属项目，也可以保留Editor当前项目并在Dashboard中把仓库移动/克隆到该项目。Chaos Kitchen选择保留 `elementsword/chaos kitchen 2022-3-62f1`，把 `chaos kitchen` 仓库从 `chaos kitchen 2026-08-27-15-48-33` 迁移到前者；迁移完成后再让本地workspace指向目标项目中的现有仓库，不创建第三个仓库，也不启用首次全量Push。
- 进一步通过UVCS CLI确认组织中已经存在正确目标仓库 `chaos kitchen 2022-3-62f1/chaos kitchen`，而本地workspace错误指向 `chaos kitchen 2026-08-27_15-48-33/chaos kitchen`。当前workspace状态干净，因此无需迁移或新建仓库：关闭Editor后在Hub中只断开Source Control，保留Unity Cloud连接，再选择目标Cloud Project下的现有 `chaos kitchen` 仓库即可。
- Hub的 `Connect to source control` 弹窗只有可编辑的 `Repository name`、Server location和 `Push all current changes to remote` 时，它是创建并首次上传新仓库的流程，并不是选择已有仓库的界面。若正确仓库已经存在，不应在此点击Connect；应取消后使用Hub的 `Add > Add from repository` 把现有仓库下载为新工作区，或使用UVCS Desktop/CLI把现有本地workspace切换到目标仓库。
- 正确仓库已通过Hub下载到新工作区 `E:/unity/chaos kitchen-2026-08-28-09-53-39`，workspace selector确认指向 `chaos kitchen 2022-3-62f1/chaos kitchen@elementsword@unity`。Unity版本为2022.3.62f1，HotUpdate.asmdef、Hello.cs、LoadDll.cs、HybridCLRSettings和Package配置与旧目录哈希完全一致。由于 `HybridCLRData` 被正确忽略，新工作区不会包含Installer生成的本地工具链，首次打开后需要重新运行 `HybridCLR/Installer`；Unity 2022.3还会生成 `.slnx` IDE工程文件，`ignore.conf` 应补充 `*.slnx`。
- Chaos Kitchen升级副本当前已生成约2.2GB的Library，但根目录没有ignore.conf。首次远程上传前应把原工程的 `ignore.conf` 复制到副本根目录，确保忽略Library、Temp、Obj、Build、UserSettings、Logs、IDE文件和csproj/sln等生成内容。首次连接建议取消 `Push all current changes to remote`，先在Pending Changes确认只包含Assets、Packages、ProjectSettings和ignore.conf，再手动执行Initial Check in。
- UVCS的Pending Changes中，`Assets/HotUpdate/Print.cs + meta` 属于热更新业务源码，应连同 `.meta` 一起Check in；`.meta` 保存Unity资源的GUID和导入信息，不能只传脚本而漏掉对应meta文件。
- `Game/TestHotUpdate/*_BackUpThisFolder_ButDontShipWithYourGame` 属于Unity/IL2CPP构建过程生成的备份与调试产物，不应Check in；同一构建输出目录中的exe、Data、DoNotShip、BackUpThisFolder、BurstDebugInformation等通常都应排除。当前 `ignore.conf` 已忽略Build/Builds但没有忽略自定义输出目录Game，因此应把 `/Game` 加入忽略规则，或以后统一把Player输出到已忽略的Build/Builds目录。
- Pending Changes不能直接全选：一般提交 `Assets`（含`.meta`）、`Packages`、`ProjectSettings`、`ignore.conf`以及确实需要共享的项目文档；忽略Library、Temp、Logs、Obj、HybridCLRData和Player构建输出。HybridCLR场景中应同步HotUpdate源码、asmdef、HybridCLRSettings及包配置，但不上传本地生成的HybridCLRData工具链。

### Git 本地仓库检查

- `git status` 查看当前是否位于 Git 仓库、工作区改动和当前分支；`git remote -v` 查看本地仓库配置的远端地址；`git branch --show-current` 查看当前分支；`git rev-parse --show-toplevel` 查看仓库根目录。
- Git 只会上传已提交并 push 的跟踪内容；Unity 项目应使用适合 Unity 的 `.gitignore`，保留 Assets、Packages、ProjectSettings，并忽略 Library、Temp、Obj、Logs、Build 等可生成目录。

### 实战工程：Chaos Kitchen Demo（2026-08-26 评估）

#### 评估范围与结论

- 已静态检查工程的自定义脚本、Prefab、三个场景、Build Settings、Input Actions、ScriptableObject 数据、UGUI、Packages 和 ProjectSettings；最新 `Assembly-CSharp.dll` 的生成时间晚于自定义脚本，说明当前脚本已被 Unity 编辑器成功编译。
- 已于 2026-08-26 成功生成 Windows x64 Mono 独立构建，目录为工程下的 `Game`：包含 `chaos kitchen.exe`、`chaos kitchen_Data`、`UnityPlayer.dll`、`UnityCrashHandler64.exe` 和 `MonoBleedingEdge`，共178个文件、约197.5 MB。`boot.config` 未发现 Development Build 调试连接标记；本次尚未发现该构建对应的 Player.log，因此仍需实际运行并验收完整流程。
- 工程使用 Unity `2022.1.25f1`、URP 13.1.9、Input System 1.4.4 和 TextMeshPro 3.0.6。后续学习以 Unity 2022 LTS 为基准时，建议备份后升级到 `2022.3 LTS`。
- 以“玩法 Demo”衡量，主循环已经基本完成，大致可认为达到 85%～90%；以“可以发给面试官直接体验的作品 Demo”衡量，大致达到 85% 左右，Windows构建已经完成，主要还缺实际运行验收、错误修正和说明文档。
- 能力定位：已经越过只会生命周期、组件和零散脚本的入门阶段，具备组织一个中小型单机玩法 Demo 的初级 Unity 开发能力。工程以 Code Monkey 教程项目为基础，但排行榜、计分、教学页面以及按键监听/重绑定的控制逻辑和 UI 均由本人独立增加，因此不属于单纯照搬教程，已经能够证明对现有工程进行功能设计、接入和扩展的能力。

#### 工程已经证明实际应用过的能力

- 完整游戏流程：MainMenu、Loading、Game 三个场景，以及开始倒计时、游戏中、暂停、恢复、结束、输入玩家名和排行榜闭环。
- Unity 组件与生命周期：MonoBehaviour、Awake/Start/Update/OnDestroy、序列化引用、Prefab 实例化、场景切换、Animator、粒子、灯光、音频和世界空间 UI。
- C# 架构：`BaseCounter` 继承与虚方法重写、`IKitchenObjectParent`/`IHasProgress` 接口、多态、泛型集合、Lambda、C# event、自定义 EventArgs、订阅与取消订阅。
- 状态机：GameManager 的等待/倒计时/游玩/结束/暂停状态，以及 StoveCounter 的生食/烹饪/熟食/烧焦状态。
- 协程：煎制、烧焦计时和脚步声时序；已经能把协程用于实际玩法，而不只是理解 `yield return` 语法。
- 交互与物理：LayerMask、Physics.Raycast 选择柜台、CapsuleCast 移动碰撞与分轴滑动、触发式交互和手持物父子关系切换。
- 新输入系统：键盘与手柄操作、交互式按键重绑定、重复按键校验，以及将 Binding Override 保存为 PlayerPrefs JSON。
- 数据驱动：KitchenObject、菜谱、切割、煎制、烧焦和音频配置使用 ScriptableObject，玩法数据与行为代码已有基本分离。
- UGUI：Button、TMP Text/TMP InputField、Scroll View、动态列表项、Image.fillAmount 进度、菜单、暂停、设置、按键重绑定、订单、计时、结算和排行榜界面。
- UI 适配基础：三个主要 Canvas 都使用 `Scale With Screen Size`、1920×1080 参考分辨率和 Match 0.5；能够使用选中焦点支持键盘/手柄导航。
- 数据持久化：PlayerPrefs、JsonUtility、分数列表、按分数/日期排序、用户名 Trim 和空值校验；音量及按键配置也能保存。
- 事件驱动表现：炉灶音效与粒子、拿取/放下/切菜/成功失败音效、选中轮廓、行走动画、柜台开合和进度 UI 根据游戏事件更新。
- 独立扩展能力：在教程主体之外独立实现排行榜、计分系统、教学/Introduction 页面，以及按键监听、重绑定控制逻辑和对应 UI；这些功能涉及 UI、输入、数据持久化和游戏流程之间的跨模块协作。
- 版本管理基础：工程存在 Unity Version Control（`.plastic`）工作区痕迹；但是否已成功 Check in 到云端仍需在 Pending Changes/Changesets 中确认。

#### 这个工程尚未证明已经掌握的内容

- 没有发现自定义 EditMode/PlayMode 测试，也没有性能分析、Frame Debugger 或目标帧率数据。
- 已确认 Windows Mono 独立构建产物结构完整，但还没有随构建提供 README、操作说明、截图或已知问题列表；发布与作品集展示材料尚未完成。
- 没有在自定义脚本中看到对象池、Addressables/AssetBundle、资源热更新、Lua/HybridCLR 热更新、NavMesh/A* 或自定义 Shader 的实际使用；此前误装的 HybridCLR 已移除，不能把安装过包单独算作掌握热更新。
- 当前业务脚本全部编译进 Assembly-CSharp，没有使用自定义 asmdef；小 Demo 可以接受，大型项目还需学习模块划分和编译依赖管理。
- UI 当前主要依靠场景序列化引用和组件之间直接订阅，足够支撑该 Demo，但还没有形成 UIView/UIManager/分层/配置驱动等可扩展 UI 框架。

#### 当前工程需要修正或确认的问题

- `OptionsUI.UpdateVisual` 把本来已经是 0～10 的音乐和音效值再次乘以 10，默认值 5 会显示成 50；显示时应直接使用返回值。
- `SoundManager` 的单个 AudioClip 播放重载没有乘全局音效音量，拿取、放下、切菜和送餐等声音不会随设置变化；应统一把 0～10 转成 0～1 后应用到所有音效。
- `GameInput` 开始重绑定时禁用 Player Action Map，但 OnCancel 只 Dispose 并发送失败事件，没有重新 Enable；取消、异常或界面中断时可能让玩家控制保持禁用。完成和取消都应恢复输入，并保存/清理当前 RebindingOperation。
- 游戏时间上限直接写死为 10 秒，适合作为快速调试值；作为展示 Demo 应改为 Inspector/ScriptableObject 可配置，并设置合理默认值。
- 暂停依靠各个系统判断 GameManager 状态，没有设置 `Time.timeScale = 0`。当前规模可以工作，但新增 Update、Animator 或音频后容易漏暂停；需要明确统一采用“状态门控”还是 timeScale 方案。
- 排行榜保存 `DateTime.ToString()` 并用 `DateTime.Parse()` 排序，跨系统区域设置可能不稳定；建议保存 UTC ticks、Unix 时间戳或往返格式 `O`。
- `KitchenObject.SetKitchenObjectParent` 发现目标已经持有物体时只打印日志，随后仍然覆盖；当前调用者大多提前判断，但接口自身应拒绝非法转移或返回成功/失败，避免形成孤立引用。
- 动态订单、盘子图标和排行榜列表会整体 Destroy/Instantiate；当前数据量很小，对 Demo 没有明显问题，扩展后再改成对象池或差量更新。
- 需要清理空 Update、未使用 using、重复/空的 SelectedCounterVisual 组件和旧序列化字段；这些不影响核心玩法，但会降低代码与 Prefab 的整洁度。
- 参考分辨率是 16:9，而 PlayerSettings 默认窗口为 1024×768（4:3）；必须实际检查 1920×1080、1024×768、16:10 和超宽屏下的锚点、滚动列表和弹窗布局，并补充 Safe Area 处理意识。

### ECS 与 DOTS（方向性专项，2026-12-08 新增）

- 本节为新增专题的知识要点整理，尚未在 Unity 工程中实操验证；详细内容见 `Unity面试体系/Unity_ECS与DOTS面试总结.md`。
- ECS 把数据与行为分开：Entity 只是 index+version 的 ID，Component 是只含数据的 struct 且按类型连续存放，System 批量遍历匹配实体；Unity 的实现是 `com.unity.entities`（Entities 1.0 起支持 Unity 2022.3 LTS），配合 Job System 并行、Burst 生成 SIMD 机器码，合称 DOTS。
- MonoBehaviour 的组件组合不是 ECS：GameObject 仍是托管对象、组件是 class、数据散落在堆上、逻辑由每个对象自己的 Update 驱动；ECS 的区别在数据布局与执行方式，不在“有没有组件”。
- ECS 快的四个来源是 cache 友好（同类型数据连续存放）、没有每对象的托管与虚调用、Burst 可向量化、Job 可多核并行；但结构变更、同步点、把数据拷出 chunk、单线程系统都会吃掉收益，ECS 本身不保证更快。
- Archetype 是一组组件类型的组合，Chunk 是 16 KiB 连续内存块且只放同一 archetype 的实体；查询就是找出匹配的 chunk 再遍历。
- 增删组件会换 archetype 并迁移 chunk，属于结构性变更，代价远高于改字段值；优化手段是用标记组件配合 `WithAll/WithNone` 过滤、用 `IEnableableComponent`（1.x）开关组件、用 `EntityCommandBuffer` 批量延后，而不是逐帧 `AddComponent`/`RemoveComponent`。
- Entity 销毁后 index 会复用，靠 version 区分新旧，因此不要跨帧缓存 Entity 而不校验存在性；它没有引用语义，也不能像 GameObject 那样挂脚本。
- `IComponentData` 只能放非托管字段（数值、`bool`、其他 struct、`FixedString`、`Entity`），不能放 class 引用或 `List`；需要引用型数据时用 `ISharedComponentData`（按值分组、会拆 chunk）、`IBufferElementData`，或把引用放到 GameObject 表现层。
- System 执行顺序由 SystemGroup 决定（Initialization → Simulation → Presentation），用 `[UpdateInGroup]`/`[UpdateBefore]`/`[UpdateAfter]` 控制，不能依赖代码书写顺序；`ISystem` 是非托管 struct 可 Burst，`SystemBase` 是托管 class 便于调试但 Burst 受限。
- Job System 里不能访问 `UnityEngine.Object`、不能分配托管内存；`NativeArray` 等容器要按 `Allocator.Temp/TempJob/Persistent` 选择并 `Dispose`，忘记释放会泄漏并触发安全系统报错；`[ReadOnly]` 标注能让安全系统调度更多并行。
- 同步点（`Complete()`、访问 Job 写入的数据、执行 ECB）会让主线程等待，是 ECS 性能调优重点；Burst 方法里不能写 `Debug.Log` 字符串插值、`try/catch`。
- 标准工作流是 SubScene + Authoring MonoBehaviour + Baker 烘焙成 Entity；Entities 1.0 用 `Baker<T>` 取代 `ConvertToEntity`，并把 `Translation/Rotation/Scale` 合并为 `LocalTransform`（`LocalToWorld` 仍由系统计算）。
- 适用边界：同屏大量同构单位（RTS、弹幕、群集、交通流）、确定性模拟与回放、服务器纯逻辑模拟；不适合 UI、少量对象、以状态机和动画事件为主的角色、需要频繁在 Inspector 调参的原型；常见折中是 ECS 做模拟、GameObject 做表现。

### 编辑器工具链（概念级，2026-12-09 新增）

- 编辑器工具链的价值是把“每次导入模型手工改缩放/材质/碰撞”这类重复劳动变成一次性规则或一个按钮；社招问“做过工具吗”，实际在问有没有主动消除重复劳动、懂不懂编辑器数据模型、工具能不能给别人安全使用。
- 五个扩展入口按用途区分：`[MenuItem]` 加菜单命令；`EditorWindow` 做独立工具窗口（跨对象、跨资产的批量操作）；`CustomEditor` + `OnInspectorGUI` 改某个组件的面板；`PropertyDrawer` 只改某字段/类型的绘制；`AssetPostprocessor` 挂资源导入管线。另有 `AssetModificationProcessor`（拦截保存）、`[InitializeOnLoad]`（编辑器加载钩子）、`EditorApplication.delayCall`（推迟到帧末）。
- 必须用 `SerializedObject`/`SerializedProperty` 而不是直接改字段：直接改会同时丢掉撤销、多选编辑、Prefab Override 记录和延迟应用；标准流程是 `Update()` → 读写 property → `ApplyModifiedProperties()`。
- `Undo.RecordObject` 负责“可撤销”，`EditorUtility.SetDirty` 负责“可保存”，两者缺一不可；创建/销毁用 `Undo.RegisterCreatedObjectUndo`/`Undo.DestroyObjectImmediate`；多选编辑要遍历 `targets` 而不是只处理 `target`。
- `AssetDatabase` 是编辑器里操作资产的入口（`FindAssets`、`GUIDToAssetPath`、`Refresh`、`SaveAssets`、`ImportAsset`），运行时不存在；导入管线里改了 `importer` 设置不会自动生效，必须 `SaveAndReimport()` 或 `ImportAsset(..., ForceUpdate)`。
- 编辑器代码不能进构建：放在名为 `Editor` 的文件夹，或用 asmdef 把平台限制为 Editor；`#if UNITY_EDITOR` 只用于小段分支，不要包住整个业务类；工具逻辑与运行时逻辑要分层。
- 批处理构建用 `Unity.exe -batchmode -quit -executeMethod 类.方法`，方法内调 `BuildPipeline.BuildPlayer`，失败时 `EditorApplication.Exit(1)` 给 CI 非零退出码；batchmode 没有界面只能看日志，且同样会抢工程锁。
- 常见坑：忘记 `SetDirty` 导致改动丢失；每帧 `new SerializedObject` 导致 Inspector 卡顿；批量改 Prefab 实例产生大量 Override（应改 Prefab 资产本体）；工具不幂等，点两次结果翻倍。
- 面试按“问题 → 做法 → 效果”准备一个真实工具案例，比背 API 有效；给策划/美术用的工具要防误操作、可重复执行、有进度和日志。
- 2026-12-09 另补《Unity 编辑器工具链：从零实操》：六个文件不到 200 行，按 MenuItem → EditorWindow → CustomEditor → PropertyDrawer → AssetPostprocessor → 批量工具的顺序给出可运行代码，并附操作步骤、验收清单和常见坑速查。**尚未在 Unity 工程里实际运行**，验收以 `Ctrl+Z`、多选、Prefab Override 蓝线、重导入触发四条为准。
- 2026-12-10 补《Unity 编辑器工具链：机制与问答补遗》，把追问出的机制归档：四个对象（`target`/`Editor`/`SerializedObject`/`SerializedProperty`）的关系；`PropertyField` 既画又收输入、`propertyType` 由字段声明类型决定；Undo 的“记录与组”区别——一次 `RecordObjects` 只产生一条记录，`Collapse` 只解决跨组，`Increment` 解决范围污染；Prefab 属性覆盖表（`target + propertyPath + value`）与“属性修改要登记、结构变更/改名不用”的判定；`OnSceneGUI`/`Handles`（`DrawWireDisc` 是平面圆不是圆柱）；`AssetDatabase` 的 GUID 与批量包裹；UI 图 mipmap 与 PPU 概念。

### 地形生成（2026-12-15 新增）

- 地形数据链：`TerrainData.terrainLayers` 数组（下标 0=草、1=岩）→ 混合图 `[256,256,层数]` 权重（每像素相加 = 1）→ `SetHeights` / `SetAlphamaps` → `Terrain` 渲染 + `TerrainCollider` 碰撞；顺序必须是先定分辨率与图层，再写数据。
- `BuildHeights`：每格先算 `FBM` 得到山坡高度 `h`，再 `Clamp01(h*1.25-0.12)` 拉对比；用离中心距离 `d` 算 `blend`（内圈 0.06 为 0、外圈 0.16 为 1、中间 `InverseLerp` + `SmoothStep`）；最后 `Lerp(SpawnHeight, h, blend)` 混合后写入 `heights[y,x]`。
- 数值函数：`Lerp(a,b,t)=a+(b−a)t`（不夹 t）；`InverseLerp(a,b,v)=(v−a)/(b−a)` 夹到 0~1；`SmoothStep=3t²−2t³`；`Clamp01` 夹 0~1。
- `FBM`（自写函数）= 多层 `Mathf.PerlinNoise` 加权平均：octaves 4、freq 3.2、amp 1；每层频率×2、权重×0.5，加 `i*17.3` 偏移避免重合，最后除以权重和 `norm`。
- `BuildSplat`：`data.GetSteepness(nx,ny)` → `InverseLerp(15,38)` → `SmoothStep` 得 `rock`；再 `rock*0.8 + noise*0.2`（`PerlinNoise(nx*24, ny*24)`）打散边界；草 = `1-rock`；第三维下标与 `terrainLayers` 一致。
- `TerrainLayer`：`diffuseTexture`（颜色）、`normalMapTexture`（法线，null = 无凹凸）、`tileSize`（每多少米重复：草 10、岩 22）、`smoothness`（草 0.12、岩 0.18）、`metallic` 0。
- UV 是“在贴图上取哪个位置”的坐标（0~1 是整张图）；地形 UV = `世界坐标 ÷ tileSize`，需 `wrapMode = Repeat`；“从哪里开始”是 offset，不是 UV。
- 法线贴图存表面朝向不是颜色：导入要 `textureType = NormalMap`、`sRGBTexture = false`、Repeat；ambientCG 用 `NormalGL`（与 Unity 一致）。
- `LoadPbrTexture`：加载贴图；文件名含 `Normal` 时纠正导入设置并 `SaveAndReimport`，重导后重新 `LoadAssetAtPath` 返回；找不到返回 `null` → 退回程序化噪声。
- 可调参数：TerrainSize 256 / TerrainHeight 40 / HeightRes 257 / AlphaRes 256；SpawnFlatRadius 0.10（内圈≈15 米、外圈≈41 米）；SpawnHeight 0.18（7.2 米）；岩石阈值 15°~38°；噪声权重 0.8+0.2；加第 3 层要同时改 `terrainLayers`、混合图第三维、权重（上限约 8 层）。
- 坑：URP 下没指定 Terrain/Lit 材质会变粉；Terrain 与 TerrainCollider 都要赋 `terrainData`（否则空白/穿地）；`terrainLayers` 顺序与混合图通道必须一致；权重和不为 1 会发黑；重复生成前先删旧 `Terrain_Test`。

## 正在学习

- 当前主线调整为：先补牢C#集合、Dictionary、泛型和LINQ，再在已升级到Unity 2022.3.62f1的Chaos Kitchen正确UVCS工作区中完成HybridCLR真实热更新闭环，随后完成AssetBundle资源热更新闭环。资源更新与程序集代码更新是两个系统，最终再组合。
- 当前C#阶段已完成集合/LINQ、委托/Action/Func/event、C++模板与C#泛型差异、协变逆变、值类型/引用类型和装箱基础。剩余仅按顺序补：空值与异常处理 → Task/UniTask取消和异常 → Assembly/Type/MethodInfo反射；完成后停止扩展零散语法，直接回到HybridCLR。
- AssetBundle 学习顺序：本地打包与同步/异步加载 → 依赖和 AssetBundleManifest → `Unload(false/true)` 与引用生命周期 → UnityWebRequestAssetBundle 下载、缓存、Hash/CRC和版本清单 → 搭建最小资源热更新流程。
- HybridCLR当前已完成安装、HotUpdate程序集划分和Editor反射调用验证，但这还不等于真实热更新。剩余顺序：确认Generate/All与Windows IL2CPP Player基础包成功 → 收集并加载AOT补充元数据DLL → 将HotUpdate.dll作为可替换资源加载 → 修改HotUpdate代码后只重新CompileDll/替换DLL，不重建EXE → 在Player中验证行为变化 → 再补版本清单、下载、Hash校验、缓存与回退。
- UGUI 已经在 Chaos Kitchen 中完成菜单、设置、订单、Scroll View 排行榜和动态列表实战；当前重点转为不同宽高比适配、Safe Area、UI 分层架构和列表性能。
- 将教程基础加个人扩展的完整 Demo 收尾成可独立交付的作品：独立构建已经完成，当前重点是修复边界问题、运行构建验收、README 和面试讲解整理。
- 2026-12-08：新增《Unity C# 反射与特性》《Unity ECS 与 DOTS 面试总结》两篇专题并更新面试体系总目录；C# 反射作为 HybridCLR 的前置补齐，ECS 先建立概念与取舍判断，暂不把 DOTS 包引入现有工程。

## 需要复习

- 已搭建按钮调节音量、按键重绑定及 PlayerPrefs 恢复的设置页；继续补做 Slider、Toggle、Dropdown 版本，并统一“界面显示值—业务值—AudioSource 0～1值”的换算。
- RectTransform 的 Anchor、Pivot、Anchored Position 与不同分辨率下的布局表现。
- C# 版本的 BFS、Dijkstra 和 A* 代码实现；此前主要详细阅读了 C++ A*。
- UniTask 的取消、异常处理、`Forget()` 和 GameObject 生命周期绑定。
- Shader 的实际编写、顶点/片元阶段及 URP Shader Graph 实操。
- AssetBundle 依赖、卸载、缓存、版本清单和完整热更新工程实践。
- NavMesh 烘焙、动态障碍、OffMeshLink 和 NavMeshAgent 参数实操。
- Unity Version Control 的 Pending Changes、Check in 和从其他设备恢复项目的完整操作。
- 反射：`Assembly`/`Type`/`MethodInfo` 的手写调用链、`Delegate.CreateDelegate` 缓存，以及 `[Preserve]`/`link.xml` 在 IL2CPP 真机裁剪下的实际表现。
- ECS：Entities 1.0 的 Baker、`SystemAPI.Query`、`IJobEntity` 最小工程，以及 Archetype/Chunk 与结构变更开销的实测。
- 编辑器工具：挑一个真实场景写最小工具（如用 `AssetPostprocessor` 统一模型导入设置，或用 `EditorWindow` 扫描全工程 Prefab 的空脚本），验证 SerializedObject 与 Undo 的实际行为。

- 地形生成：不看书复述 `BuildHeights` 的 blend 推导（内圈 0.06 / 外圈 0.16，`InverseLerp` → `SmoothStep` → `Lerp`）与 `BuildSplat` 的 rock 权重；确认菜单跑出的地形与参数一致。
- 【未理解 · 2026-12-22】四元数与万向节锁：会用 `Quaternion.Euler / LookRotation / Slerp`，但「x=90° 时 `Euler(90,10,0)` 与 `Euler(90,0,−10)` 等价」的直觉没通。见《Unity 四元数与万向节锁（学习笔记）》：已验证的数值事实、未理解点、解释尝试和视频链接；下次按笔记 §8 的三件事复习（Unity 里跑 `Quaternion.Angle` 验证 → 看 B 站“无伤理解万向死锁” → 能背面试三句话）。
- 【未理解 · 2026-12-22】地形生成：《Unity 地形生成代码笔记》标为未理解；重看 BuildHeights 的 blend / Lerp 推导、FBM、BuildSplat、TerrainLayer 与 UV。
- 2026-12-22 同日更新：用户确认 Terrain 概念差不多懂了（Terrain 组件 + TerrainCollider + TerrainData + TerrainLayer，以及“一般会用吗”的适用场景）；状态改为「概念基本理解」，BuildHeights / BuildSplat 等代码细节仍在复习清单里。
- 【未理解 · 2026-12-22】Shader：见《Unity Shader 入门（学习笔记）》——Shader 是什么、渲染流程、最小 URP Shader、光照模型、高频概念、性能与面试题；HLSL 语法、顶点变换、光照公式还没消化。
- 【没学过 · 2026-12-22】灯光与粒子系统：`Light`（`type`/`color`/`intensity`/`range`）与 `ParticleSystem`（`main` / `emission` / `shape` 模块，`main` 是 struct 属性但改字段会写回系统）；见《Unity 灯光与粒子系统（学习笔记）》。
- 【没学过 · 2026-12-22】Mesh 与 Renderer：Mesh 数据（vertices / triangles / normals / uv…）、MeshFilter 持有 Mesh、MeshRenderer 用 Material 画、`sharedMesh` vs `mesh` / `sharedMaterial` vs `material`；视频推荐见《Unity Mesh 与 Renderer（学习笔记）》。
- 【浅学 · 2026-12-23】渲染管线与 Mesh 概念：Built-in / URP / HDRP / SRP 的区别、顶点 = xyz 坐标、三角形 = 3 个顶点编号、法线 / 切线 / UV / submesh；见《Unity 渲染管线与 Mesh 概念（浅学笔记）》。
- 2026-12-23 文档整合：上面的 Shader 入门、Mesh 与 Renderer、渲染管线与 Mesh 概念 三篇学习笔记内容重复，已合并为《Unity 渲染基础（Mesh / Shader / 渲染管线）学习笔记》，旧三篇删除（状态仍是「浅学」）；另新增《Unity 学习状态看板》汇总各笔记状态与缺口专题。

## 下一步计划

- 第一优先级：集合、LINQ、委托、Action、Func与event不再单独创建练习项目，改为在Chaos Kitchen后续功能中自然使用；继续补齐泛型与 `where T` 约束、值类型/引用类型、class/struct、装箱拆箱、空值与异常处理，再进入HybridCLR闭环。
- C#剩余三个短专题：① `null`、`?.`、`??`、Try模式、UnityEngine.Object假null与try/catch/finally；② Task/UniTask的await、异常传播、CancellationToken和GameObject生命周期取消；③ HybridCLR加载过程需要的Assembly、Type、MethodInfo、Activator和反射调用。序列化/JSON在Chaos Kitchen已有实战，后续按项目需要复习，不单开主线。
- 第二优先级：在当前Unity 2022.3.62f1正确UVCS工作区完成HybridCLR Player真实热更新最小闭环；验收标准是基础EXE不重建，只替换HotUpdate DLL后Player行为发生变化。Editor中反射输出Hello不算完成。
- 第三优先级：完成AssetBundle最小闭环：打包一个Prefab及其贴图/材质依赖，本地异步加载、实例化并正确卸载；然后扩展为HTTP下载、版本比较、Hash/CRC校验、缓存和失败回退。
- 第四优先级：使用Profiler完成一次真实性能分析，能够定位GC.Alloc、CPU热点、Canvas重建和Instantiate/Destroy，并针对发现的问题实施复用、对象池或降频，而不是只背优化规则。
- 第五优先级：各做一个小型实操补足物理/Trigger、Animator状态机、NavMeshAgent寻路和URP基础Shader；这些不需要立即做到大型系统，但必须从“听过”提升到“亲手运行过”。
- 最高优先级：修复 Chaos Kitchen 的音量显示、全局音效缩放和重绑定取消恢复输入三个问题。
- 实际运行当前 Windows 构建，完成“主菜单→教学→游戏→暂停/设置→结束→输入名字→排行榜→重启后数据仍存在”的完整回归测试，并检查 Player.log。
- 检查 16:9、16:10、4:3 和超宽屏 UI；验收后归档可发布版本，并补充 README、操作方式、功能列表和已知问题。
- 将已经独立完成的排行榜、计分、教学页面和按键重绑定整理进 README，明确标出“教程基础功能”和“个人扩展功能”，并准备在面试时讲清数据流、事件关系和实现取舍。
- 将10秒游戏时长改成可配置参数，修正排行榜日期序列化和 KitchenObject 父级转移的防御性检查；这些属于代码健壮性提升，不是新增玩法的硬性要求。
- 用 Profiler 检查 GC、Instantiate/Destroy 和 UI 重建，并为计分或菜谱匹配补一个简单 EditMode 测试。
- 在单独小示例中用对象池完成子弹或伤害飘字，不必为了使用对象池强行重构当前低频UI列表。
- 当前版本验收并备份后，再使用 Unity 2022.3 LTS 打开副本完成升级验证。
- 在 Unity 场景中实际运行 A* 或 NavMesh 寻路。
- 完成一次 UVCS Check in，并确认 Unity Cloud Dashboard 中出现最新 Changeset。
- 补两个短实操：① 在隔离脚本里做“反射调用 → 缓存 `MethodInfo` → `Delegate.CreateDelegate` 绑定”的前后耗时对比；② 需要面向 DOTS 岗位时，在独立 Unity 2022.3 工程安装 `com.unity.entities`，跑通 SubScene + Baker + 一个移动 System 的最小示例，不在 Chaos Kitchen 里直接引入 DOTS。

## 更新记录

- 2026-12-23：文档去重整理：把 Shader 入门 / Mesh 与 Renderer / 渲染管线与 Mesh 概念 三篇重复笔记合并为《Unity 渲染基础（Mesh / Shader / 渲染管线）学习笔记》，旧三篇删除；新增《Unity 学习状态看板》（笔记状态 / 缺口专题 / 下一步）；总目录附录更新、《坐标向量与四元数面试总结》加笔记链接、《灯光与粒子系统》配套链接改名。
- 2026-12-23：新增《Unity 渲染管线与 Mesh 概念（浅学笔记）》（状态：浅学）——Built-in / URP / HDRP / SRP 对比表、Mesh 名词表、用数字讲三角形/索引、渲染过程与光照概念；总目录附录加链接，学习记录加【浅学 · 2026-12-23】一条。
- 2026-12-22：新增《Unity Mesh 与 Renderer（学习笔记）》（状态：没学过 / 待学），记录 Mesh / MeshFilter / MeshRenderer / SkinnedMeshRenderer / Material / Shader / Texture 的关系、Mesh 数据、submesh、sharedMesh 与 mesh 的坑及视频推荐；总目录附录加链接、学习记录加【没学过】一条。
- 2026-12-22：新增《Unity 灯光与粒子系统（学习笔记）》，标记「没学过」；总目录附录加链接，学习记录「需要复习」加【没学过】一条（Light 点光源、ParticleSystem 的 main/emission/shape 模块）。
- 2026-12-22：用户确认 Terrain 概念差不多懂了：把《Unity 地形生成代码笔记》状态改为「概念基本理解（代码细节待复习）」，总目录附录同步；学习记录追加说明。
- 2026-12-22：新增《Unity Shader 入门（学习笔记）》并标记「未理解」；给《Unity 地形生成代码笔记》加「未理解（2026-12-22 用户标记）」状态；总目录附录同步标注；学习记录「需要复习」补【未理解】两条（地形生成、Shader）。
- 2026-12-22：新建《Unity 四元数与万向节锁（学习笔记）》，标记状态「未理解」；记录已验证的数值事实（x=90° 时朝向由 y−z 决定、`Euler(90,10,0)==Euler(90,0,−10)` 等）、面试三句话、解释尝试与外部链接。学习记录「需要复习」加一条【未理解】。本次无代码改动。
- 2026-12-15：新增《Unity 地形生成代码笔记》，把 TerrainGenerator 讲过的要点归档：Build 六步与顺序约束、BuildHeights（FBM/对比度/距离→blend→Lerp）三格算例、BuildSplat（坡度→rock 权重、噪声打散、权重和=1）、TerrainLayer 的 normalMapTexture/tileSize/smoothness、UV 与平铺、法线导入设置、LoadPbrTexture 的加载与纠正逻辑、可调参数与常见错误。同步记录了 `LoadPbrTexture` 重导后改为重新加载贴图的修正。
- 2026-12-12：新增《Unity 名词速查（地形 / 资产 / 编辑器）》，把 Terrain、TerrainData、TerrainLayer、TerrainCollider、Heightmap、Splatmap、Material、Shader、PPU、mipmap、SerializedObject、Undo 组等名词按四类整理成表，附数据串接图和常用 API 速查；总目录加“附录”入口。属名词整理，未新增实操。
- 2026-12-10：补《Unity 编辑器工具链：机制与问答补遗》，归档对象关系、Undo 组模型、Prefab 覆盖表、Scene 手柄、AssetDatabase、mipmap/PPU；示例目录同时修正 04/08 两处 `RecordPrefabInstancePropertyModifications` 与批量操作的撤销分组。仍未在 Unity 工程中实际运行。
- 2026-12-09：补《Unity 编辑器工具链：从零实操》，把五个入口拆成可运行代码 + 操作步骤 + 验收清单（Ctrl+Z、多选、Prefab Override、重导入四条）；对应复习项改为“照着跑一遍”。仍未在工程中实际运行。
- 2026-12-09：新增《Unity 编辑器工具链面试总结（概念级）》，面试体系由 26 个专题扩为 27 个；学习记录补五个编辑器扩展入口、SerializedObject/Undo、AssetDatabase 与批处理构建要点。属概念整理，本次未写真工具。
- 2026-12-08：新增《Unity C# 反射与特性》《Unity ECS 与 DOTS 面试总结》两篇专题，面试体系由 25 个专题扩为 26 个；学习记录补充反射与 ECS 要点、两项复习和一项实操计划。属文档整理，尚未在 Unity 工程中验证。
- 2026-09-07：补充C#无形参Lambda写法，涵盖空括号、单表达式/语句块、Action与Func返回值、Button无参监听，以及Toggle传参但忽略参数时使用下划线。
- 2026-09-04：补充C#方法参数out，说明变量写回、所有返回路径必须赋值、Try模式、Raycast命中信息、out声明/丢弃，并区分ref和泛型协变out。
- 2026-09-04：系统补充Unity异常管理，涵盖生命周期回调、协程延后异常、Task/UniTask传播、取消与失败区分、Unity API结果检查、Debug.LogException和全局日志收集边界。
- 2026-09-04：补充父子物体Update/LateUpdate关系，明确Hierarchy不决定脚本顺序、Transform变换立即传播、所有Update早于LateUpdate，并记录摄像机与世界空间UI同处LateUpdate时的顺序处理方案。
- 2026-09-04：系统补充Animator State、GameObject Active与Animator Enabled的三层关系，涵盖activeSelf/activeInHierarchy、停用组合、状态保留、对象池重置、StateMachineBehaviour回调、暂停方式、TimeScale与Culling影响。
- 2026-09-03：记录世界空间UI“对准摄像机位置”与“跟随摄像机方向”的区别，用摄像机原地转向解释示例1/2与3/4的行为差异。
- 2026-09-03：补充Scene视图与Camera的双向对齐菜单，区分Align View to Selected和Align With View，并注明精确预览摄像机输出使用Game视图。
- 2026-09-02：补充C#字符串插值语法、F2数字格式、花括号转义及Unity高频字符串构造的GC注意事项。
- 2026-08-31：补充UniTask是否完全替代协程：能力覆盖大但无需全量迁移，记录包依赖、IEnumerator API、NextFrame/Yield时机和GameObject停用与destroyCancellationToken生命周期差异。
- 2026-08-31：增加一个UniTask按钮等待完整示例，串联void事件入口、UniTask业务方法、Delay、Forget异常记录、destroyCancellationToken取消和finally恢复UI状态。
- 2026-08-31：补充 `UniTask<T>` 返回异步结果及Resources异步加载示例，明确return完成任务、外层await取得结果的执行关系。
- 2026-08-31：补充 `UniTask.WhenAll` 串行/并发对比、总耗时、元组结果、异常与取消边界，明确并发等待不等于创建多线程。
- 2026-08-31：在协程文档顶部新增一分钟快速复习，涵盖IEnumerator/Coroutine、MoveNext/Current、常见yield、句柄停止、GameObject与enabled生命周期差异及UniTask对照。
- 2026-08-31：按“只学Unity高频用法”进入UniTask专题；确认Chaos Kitchen尚未安装UniTask，将最小范围限定为await顺序、PlayerLoop主线程、destroyCancellationToken和顶层Forget异常观察，不立即修改Packages依赖。
- 2026-08-31：新增《Unity C# 空值与异常处理》，整理null运算符、Nullable、UnityEngine.Object假null、Destroy后托管/原生对象差异、try/catch/finally、throw堆栈与Try模式选择。
- 2026-08-31：再次收紧后续路线：C#只剩空值/异常、Task/UniTask、反射三个短专题；随后完成HybridCLR真实Player闭环、AssetBundle资源闭环、两者组合、Profiler实测，再补物理/动画/NavMesh/Shader小案例。
- 2026-08-31：用每帧1000单位/60FPS示例解释装箱影响：托管对象分配、垃圾累积、GC扫描回收和帧耗时尖峰，并整理泛型容器、具体Action参数和避免高频object转换等减少方式。
- 2026-08-31：补充装箱值能否修改：原变量和普通拆箱副本均不影响盒内值，常规方式是重新装箱；注明可变struct接口调用/反射/unsafe的高级例外。
- 2026-08-31：补充装箱的跨语言定位：.NET/CLR机制、Java包装类差异、C++通用包装类比，以及Unity IL2CPP不会消除C#装箱语义。
- 2026-08-31：扩展装箱与拆箱：装箱值副本、准确类型拆箱、struct转接口、泛型约束调用、常见隐式装箱来源和Unity高频路径GC注意事项。
- 2026-08-31：纠正“只有class是引用类型”和“引用就是裸地址”的简化说法，补充数组/string/delegate/interface、引用变量重新赋值、值类型术语和struct浅复制边界。
- 2026-08-31：新增《Unity C# 值类型、引用类型与装箱》，从赋值复制语义、class/struct、Unity Vector3副本、方法传参、string、栈堆误区、装箱和Nullable展开下一阶段C#学习。
- 2026-08-31：记录协变逆变的实际使用频率：系统接口/委托中高频间接使用，自定义out/in在普通Unity业务中较少、在框架API设计中更常见。
- 2026-08-31：补充协变与虚方法多态的关系：泛型接口视角改变不影响对象真实类型和override派发，并区分非virtual/new方法隐藏。
- 2026-08-31：补充普通继承与泛型变体的区别，用Dog工厂、Animal医生和Dog笼子解释协变、逆变与不变并非“子类使用基类成员”。
- 2026-08-31：展开C#泛型协变/逆变：用Producer、Consumer、IEnumerable、Action和Func解释out同向、in反向、List不变，并记录引用类型、普通类和数组协变等边界。
- 2026-08-31：新增《Unity C# 泛型与C++模板区别》，重点整理编译模型、where约束、隐式能力、模板特化/非类型参数、运算符、协变逆变及IL2CPP/HybridCLR泛型关系。
- 2026-08-31：根据用户学习方式调整计划：集合、LINQ和委托不做孤立练习，后续在真实Unity工程功能中巩固；下一段C#学习聚焦泛型、值/引用类型、GC、空值与异常，然后继续HybridCLR。
- 2026-08-31：补充C#委托与C++函数指针、函数对象、Lambda和std::function的对应关系，明确委托最接近std::function而非单纯函数指针。
- 2026-08-31：确认Action和Func的核心差异是返回值，并补充Func多播只返回最后结果、异步回调优先Func<Task>及特殊ref/out签名使用自定义delegate。
- 2026-08-31：补充Action与Func泛型参数对照：Action尖括号全部表示输入，Func最后一个表示输出，其余表示输入；纠正“Func作为返回值”和“Action是初始化类型”的表述。
- 2026-08-31：新增《Unity C# 委托、Action、Func与event》，整理自定义delegate、预定义委托、回调传值、event发布权限、Unity订阅生命周期和Lambda取消订阅陷阱。
- 2026-08-31：根据当前学习状态重排路线：C#集合与LINQ → HybridCLR真实Player热更新闭环 → AssetBundle资源热更新 → Profiler实测优化 → 物理/动画/NavMesh/Shader小型实操；修正已经过时的“另建Unity 2022.3工程”计划，后续使用当前2022.3.62f1正确UVCS工作区。
- 2026-08-31：补充LINQ适用范围和前提：System.Linq、IEnumerable序列、Dictionary键值对查询、Unity对象集合，以及单个对象与null集合不能直接查询的边界。
- 2026-08-31：补充LINQ方法括号内Lambda的本质：Lambda作为Func参数传入，说明Where、Select和OrderBy分别如何使用其返回值，并给出普通命名方法与foreach的等价写法。
- 2026-08-31：为LINQ补充按筛选、转换、查找、判断、排序、统计、分组、分页和生成集合分类的速查表，并加入Skip/Take与ToDictionary示例。
- 2026-08-31：纠正常用集合底层结构的易混点：List是动态数组而非链表，LinkedList才是双向链表；Dictionary和HashSet基于哈希结构，Queue与Stack描述的是访问顺序而不是“链表类型”。
- 2026-08-31：新增《Unity C# 常用集合与LINQ》，系统整理Array、List、Dictionary、HashSet、Queue、Stack的选择方法，以及LINQ常用查询、延迟执行和Unity高频路径GC注意事项。
- 2026-08-31：根据UVCS Pending Changes截图补充提交范围：HotUpdate源码与meta需要同步；Game/TestHotUpdate下的BackUpThisFolder/DoNotShip等Player构建产物不应同步，并发现当前ignore.conf尚未忽略自定义Game输出目录。
- 2026-08-28：开始HybridCLR MonoBehaviour流程，记录热更新程序集动态AddComponent、Unity生命周期支持、AOT裁剪与重新Generate/构建主包的关系，以及挂载热更新脚本的Prefab/Scene必须通过AssetBundle还原的规则。
- 2026-08-28：区分HybridCLR的Generate/All与CompileDll使用频率：前者面向基础主包生成，后者面向主包发布后的日常热更新DLL编译。
- 2026-08-28：读取Editor.log确认第二次IL2CPP失败仍是未执行Generate/All；多个obj/cpp错误均由同一C1189根因并行产生，工具链已正常调用，不再是Windows SDK问题。
- 2026-08-28：复查Windows SDK安装结果，确认10.0.26100.0的头文件、x64库、rc/mt/signtool以及VS组件注册均完整，IL2CPP系统工具链前置条件已补齐。
- 2026-08-28：诊断首次HybridCLR Player构建失败，确认同时缺少Generate/All产物与完整Windows SDK；Unity IL2CPP模块和MSVC编译器正常，Windows Kits缺失Include/Lib/bin/rc.exe，记录VS Installer修复项及正确执行顺序。
- 2026-08-28：明确区分Editor动态调用演示与真实热更新；记录“不重建EXE、仅替换DLL后行为变化”的最低验证标准、生产环境版本清单/下载/校验/回退流程，以及补充元数据必须与基础包匹配。
- 2026-08-28：验收新下载的正确UVCS工作区，确认云项目、仓库、Unity版本及HybridCLR关键文件均正确；发现需重跑Installer，并补充忽略Unity生成的 `.slnx` 文件。
- 2026-08-28：根据Hub重连截图识别当前弹窗是新建仓库流程而非选择已有仓库；记录应取消并通过 `Add from repository` 或UVCS工作区切换连接既有仓库。
- 2026-08-28：使用UVCS CLI确认正确目标仓库已经存在且当前错误workspace无待签入修改；将方案简化为在Hub保留Cloud Project、仅重连到 `chaos kitchen 2022-3-62f1/chaos kitchen`。
- 2026-08-28：根据用户指定的统一目标修正UVCS方案：保留Cloud Project `chaos kitchen 2022-3-62f1`，将现有 `chaos kitchen` 仓库迁移到该项目，而不是把Editor改连到临时的2026项目。
- 2026-08-28：核对Chaos Kitchen的Unity Cloud与UVCS绑定，确认本地Cloud Project为 `chaos kitchen 2022-3-62f1`、仓库所属Cloud Project为 `chaos kitchen 2026-08-27-15-48-33`；记录通过Hub重新关联现有Cloud Project解决ID不一致，而非简单改名。
- 2026-08-28：Chaos Kitchen成功在Editor中通过反射执行HotUpdate程序集的 `Hello.Run()` 并输出 `Hello, HybridCLR`，记录已完成阶段及尚未验证的Player热更新闭环。
- 2026-08-28：定位首次Editor验证的 `Sequence contains no matching element`：`HotUpdate.asmdef` 文件内部程序集名仍为 `NewAssembly`；记录asmdef文件名、内部name、HybridCLR配置和反射查找名称必须一致。
- 2026-08-27：补充C#程序集基础概念，区分源代码、asmdef配置、编译产生的DLL和运行时Assembly对象，并关联到HybridCLR的DLL动态加载过程。
- 2026-08-27：核对HybridCLR官方示例的版本控制规则；记录 `HybridCLRData/` 应整体忽略，以及包清单、HybridCLRSettings和热更新业务代码才应同步。
- 2026-08-27：记录Unity 2022.3升级后 `ScoreUI.cs` 的 `using Mono.Cecil;` 导致 `CS0246` 的原因与处理方式：确认未使用后删除引用，而不是补装无关依赖。
- 2026-08-27：根据“需要远程连接UVCS”补充Hub连接顺序和首次上传规则；检查发现升级副本有约2.2GB Library且缺少ignore.conf，因此要求先复制忽略配置、取消自动全量Push并在Pending Changes确认范围后再Check in。
- 2026-08-27：检查2022.3副本的Unity Cloud状态，确认云项目ID和组织ID已清空且无.plastic工作区；记录Hub旧连接弹窗的缓存刷新方式，以及Version Control Package与实际云连接的区别。
- 2026-08-27：完整阅读HybridCLR官方快速上手并记录官方最小闭环、Installer、HotUpdate asmdef、Auto Referenced、IL2CPP/.NET Framework、Editor与Player加载差异、Generate/All、DLL复制替换及Chaos Kitchen的隔离接入策略。
- 2026-08-27：纠正Unity版本选择：2022.3.63f1起属于需要Industry/Enterprise许可证的3-year/Extended LTS，Personal许可证改用2022.3.62f1；同时记录安装前需要检查许可证适用范围。
- 2026-08-27：记录Chaos Kitchen从Unity 2022.1升级到2022.3.62f1的安全流程：仅复制Assets/Packages/ProjectSettings创建副本，先验证普通Mono版本，再接入HybridCLR与IL2CPP。
- 2026-08-26：确定下一阶段主线为“AssetBundle资源热更新 → HybridCLR代码热更新”，规划在独立Unity 2022.3 LTS工程中完成两个最小闭环，避免再次污染当前Unity 2022.1 Demo。
- 2026-08-26：复查项目收尾状态，确认 HybridCLR 已从 manifest 移除、Standalone 已切为 Mono；三个优先代码问题仍存在，当前构建尚未产生 Player.log，因此把下一阶段聚焦为运行验收、健壮性修正、UI多比例测试、README、Profiler和基础测试。
- 2026-08-26：确认 Chaos Kitchen 已成功生成 Windows x64 Mono 独立构建；EXE、Data、UnityPlayer、CrashHandler 和 Mono 运行时目录齐全，将“完成构建”从项目缺口中移除，下一步改为实际运行验收和作品说明整理。
- 2026-08-26：定位 Windows x64 构建失败：项目正在使用 IL2CPP，本机有 VS 2022 C++ 编译器但缺少 Windows SDK；记录 Mono 快速构建与补全 IL2CPP 工具链两种解决方式。
- 2026-08-26：定位 Chaos Kitchen 的 HybridCLR MethodHook 异常，确认是 HybridCLR 8.14.1 与 Unity 2022.1 内部 `GetIl2CppFolder` 方法签名不兼容，并记录“未使用则移除、需要使用则升级受支持 LTS 和固定包版本”的处理原则。
- 2026-08-26：补充确认排行榜、计分、教学页面以及按键监听/重绑定控制逻辑和 UI 是在教程主体之外独立增加的功能，据此将工程评估修正为已经具备独立扩展现有 Unity 项目的能力。
- 2026-08-26：静态评估 Chaos Kitchen 工程，确认完整游戏流程、事件/接口/状态机/协程、Input System 重绑定、ScriptableObject、UGUI、音频和 PlayerPrefs/JSON 已用于真实 Demo；记录三个优先代码问题、交付缺口和下一步收尾计划。
- 2026-08-20：整理 Unity 学习目录；将面试资料、算法、代码示例和临时验证文件分区，细分 UGUI 基础控件与 xLua 案例，并补充总索引；未删除原有文件。
- 2026-08-19：复查完整历史对话并补录协程等待/API、AssetBundle 回调来源、Unity ObjectPool、A* 细节、UV/切线空间、Text/TMP 换行、EventTrigger 内置事件、Git 与 UVCS 同步范围。
- 2026-08-18：确定后续内容统一以 Unity 2022 LTS 为讲解基准。
- 2026-08-18：记录 Horizontal、Vertical、Grid Layout Group 及滚动网格的组合方式。
- 2026-08-18：记录 RectTransform 的 Anchor、Pivot、点锚定、拉伸与常用对齐方式。
- 2026-08-18：记录项目约定——普通屏幕 UI 默认优先使用 `Scale With Screen Size`。
- 2026-08-18：记录 Canvas Scaler 的 UI Scale Mode 和 Match Width Or Height。
- 2026-08-18：根据历史上下文补录 Unity 基础、生命周期、C#、协程、热更新、对象池、物理、寻路、Shader、UGUI 和 UVCS 等已学习内容，并整理复习项。
- 2026-08-18：确定“知识点自动记录”规则；记录 Canvas Render Mode。
- 2026-08-14：创建学习记录。
