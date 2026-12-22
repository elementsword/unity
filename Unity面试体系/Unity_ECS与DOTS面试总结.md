# Unity ECS 与 DOTS 面试总结

> 一句话：ECS 不是“把脚本拆小”，而是把**数据**按类型连续存放、把**逻辑**按类型集中批处理。Entity 只是 ID，Component 只是数据，System 才是代码。

这个专题属于方向性内容：通用客户端岗位通常只要求讲清概念和取舍，真正做过 DOTS 项目的岗位才会追问 Archetype、Chunk、Job 依赖和 Burst 限制。

## 1. 先把四个词分清

| 名词 | 是什么 | 容易混淆的点 |
|---|---|---|
| DOTS | Unity 的**数据导向技术栈**总称 | 不是单个包，是一组包和方法论 |
| ECS | 一种**架构模式**（Entity-Component-System） | 不是 Unity 独有，其他引擎/自研框架也有 |
| Entities | 实现 ECS 的 Unity **包**（`com.unity.entities`） | 装了这个包才谈得上 Unity ECS |
| Job System / Burst | 并行调度 / 编译器优化 | 可以单独使用，不必上 ECS |

DOTS 常见组成：

```text
Entities            实体、组件、系统、World、查询
Collections         NativeArray、NativeList、NativeHashMap 等非托管容器
Burst              把 C# 编译成 SIMD 优化的机器码
Mathematics         float2/float3/quaternion 等数学库
Physics / Graphics  对应的 DOTS 物理与渲染包
```

**MonoBehaviour 的“组件式”不是 ECS。** 它确实是“组合优于继承”，但每个 `GameObject` 仍是托管对象，组件是 class，数据分散在堆上，逻辑靠每个对象自己的 `Update` 驱动。ECS 的区别在数据的组织方式和执行方式，不在“有没有组件”。

## 2. 和传统 MonoBehaviour 的对照

| 维度 | GameObject + MonoBehaviour | ECS |
|---|---|---|
| 对象单位 | `GameObject`（原生对象 + 托管包装） | `Entity`（8 字节 ID） |
| 数据 | 组件是 class，字段散落在托管堆 | 组件是 struct，按类型连续存放 |
| 逻辑 | 每个对象自己的 `Update` | System 批量遍历所有匹配实体 |
| 调用方式 | 引擎逐个回调，托管调用 + 虚调用 | 一次循环处理整块数据，可内联、可向量化 |
| 内存访问 | 对象间跳转，cache miss 多 | chunk 内顺序访问，cache 命中高 |
| 并行 | 主线程为主，手动分线程很麻烦 | Job 自动调度到多核 |
| 调试 | Inspector 直接看、改 | 要专门的 Entities Hierarchy、Journaling |
| 上手成本 | 低 | 高（查询、烘焙、结构变更、Burst 限制） |

一句话概括取舍：**ECS 用“开发效率和使用门槛”换“同屏数量与稳定帧时间”。**

## 3. 为什么快：四个原因

以 10000 颗子弹为例，每颗有位置和速度：

```text
传统：10000 个 GameObject，每个挂 Bullet 脚本
      每帧 10000 次 Update 回调，位置和速度分散在堆上不同位置
      读一颗子弹的位置可能就要一次 cache miss

ECS：  Position 数组连续存放 10000 个 float3
       Velocity 数组连续存放 10000 个 float3
       MoveSystem 一次循环遍历，CPU 预取友好，Burst 还能自动 SIMD
```

1. **缓存友好**：同类型数据连续存放（SoA），一次 cache line 取回的数据全部有用；
2. **无托管调用**：没有每对象一次虚方法/委托调用，循环体可被内联；
3. **可向量化**：Burst 把 `float3` 运算编译成 SIMD 指令，一次算多个；
4. **可并行**：Job System 按 chunk 切分给多核，主线程只负责调度和同步。

但要强调：**ECS 不保证更快。** 结构变更（增删组件）、同步点、单线程系统、把数据拷进 `List` 再处理，都会把收益吃回去。判断依据永远是 Profiler，而不是“用了 ECS”。

## 4. 五个核心概念

### 4.1 Entity

`Entity` 只有两个 32 位字段：

```text
Index   ：在 chunk 中的位置
Version ：版本号，复用时自增
```

它不是对象，没有引用语义，不能在堆上长期保存后假设它还有效。实体被销毁后 index 会被复用，旧 `Entity` 的 version 对不上，访问时能被检测为无效引用。这一点比裸指针安全，但也意味着**不要跨帧缓存 Entity 而不校验存在性**。

### 4.2 Component：只有数据

```csharp
public struct MoveSpeed : IComponentData
{
    public float Value;
}
```

约束：

- 必须是 `struct`，实现 `IComponentData`；
- 字段原则上只用非托管类型：数值、`bool`、其他 struct、`FixedString32Bytes`、`Entity`；
- 不能放 `class` 引用、`List<T>`、`string`——这些进不了 chunk，也就没法连续存放；
- 不要写业务方法。组件是数据，逻辑放 System。

需要引用型数据时有三条路：`ISharedComponentData`（按值分组，会拆分 chunk）、把引用放到托管表现层（GameObject 侧）、或改用 `IBufferElementData` 存变长数据。

### 4.3 System：只有逻辑

```csharp
[BurstCompile]
public partial struct MoveSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        float dt = SystemAPI.Time.DeltaTime;

        foreach (var (transform, speed) in
                 SystemAPI.Query<RefRW<LocalTransform>, RefRO<MoveSpeed>>())
        {
            transform.ValueRW.Position +=
                new float3(speed.ValueRO.Value * dt, 0f, 0f);
        }
    }
}
```

两种写法要能区分：

| | `ISystem` | `SystemBase` |
|---|---|---|
| 类型 | 非托管 struct | 托管 class |
| Burst | 可以 | 受限（托管部分不能 Burst） |
| 语法 | `SystemAPI.Query`、`IJobEntity` | `Entities.ForEach`、`SystemAPI` |
| 推荐 | 新项目默认 | 需要托管对象/调试方便时 |

执行顺序由 `SystemGroup` 决定，不是靠代码书写顺序：

```text
InitializationSystemGroup  →  SimulationSystemGroup  →  PresentationSystemGroup
```

常用控制：

```csharp
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateBefore(typeof(PhysicsSystemGroup))]
public partial struct InputSystem : ISystem { }
```

### 4.4 World

`World` 是所有实体和系统的容器。默认有一个 `World.DefaultGameObjectInjectionWorld`；可以创建多个（例如客户端/服务器各自一个 World），编辑器里烘焙用的 `Baking World` 是另一个。

多个 World 意味着**实体不能跨 World 混用**，`EntityManager` 也是按 World 取的。

### 4.5 Archetype 与 Chunk

这是 ECS 性能的核心，也是面试最容易被追问的点。

- **Archetype（原型）**：一组组件类型的组合，例如 `{LocalTransform, MoveSpeed}` 是一个 archetype，`{LocalTransform, MoveSpeed, Health}` 是另一个；
- **Chunk**：16 KiB 的连续内存块，同一 chunk 只存同一 archetype 的实体；块内先放实体数组，再按组件类型各放一段数组；
- 查询（`EntityQuery`）本质是“找出所有匹配的 chunk，然后遍历”。

由此推出两条重要结论：

1. **增删组件 = 换 archetype = 数据搬家**。给实体 `AddComponent<Health>()` 时，它要从旧 chunk 复制到新 chunk，代价远高于改字段值；
2. **改字段值不搬家**。`transform.ValueRW.Position = ...` 只是写内存。

所以优化 ECS 的常见手法是：

- 用**标记组件**（tag component，空 struct）表达状态，查询时用 `WithAll/WithNone` 过滤，而不是频繁增删组件；
- 必须增删时用 `EntityCommandBuffer`（ECB）批量延后到同步点执行，避免在遍历中改结构；
- 用 `IEnableableComponent`（Entities 1.x）临时启用/禁用组件，**不触发结构变更**。

`ISharedComponentData` 还有一个副作用：它的值不同会把实体分到不同 chunk，值变化等于搬家，别把高频变化的数据放进去。

## 5. 查询与遍历：三种写法

```csharp
// 1. SystemAPI.Query + foreach（最直观，适合 ISystem）
foreach (var (t, s) in SystemAPI.Query<RefRW<LocalTransform>, RefRO<MoveSpeed>>())
    t.ValueRW.Position += new float3(s.ValueRO.Value, 0f, 0f);

// 2. IJobEntity（可并行，推荐大批量）
[BurstCompile]
partial struct MoveJob : IJobEntity
{
    public float DeltaTime;

    void Execute(ref LocalTransform transform, in MoveSpeed speed)
    {
        transform.Position += new float3(speed.Value * DeltaTime, 0f, 0f);
    }
}

// 3. 手动 EntityQuery（需要精细控制时）
var query = SystemAPI.QueryBuilder()
    .WithAll<LocalTransform, MoveSpeed>()
    .Build();
```

`RefRW<T>` 可读写，`RefRO<T>` 只读。声明只读能让 Job 安全系统允许更多并行。

## 6. Job System 与 Burst

### 6.1 Job System 解决什么

把可以并行的纯数据计算切给工作线程，主线程只做 `Schedule` 和 `Complete`：

```csharp
var job = new MoveJob { DeltaTime = SystemAPI.Time.DeltaTime };
state.Dependency = job.ScheduleParallel(state.Dependency);
```

- `ScheduleParallel` 按 chunk 并行；`Schedule` 单线程；`Run` 直接在调用线程执行（调试用）；
- 依赖链由 `JobHandle` 串起来，系统之间靠 `state.Dependency` 传递；
- 主线程读取被 Job 写入的数据、或调用 `Complete()` 时产生**同步点**，会阻塞等待。

### 6.2 NativeContainer

Job 里不能用普通 `List<T>`/`Dictionary`，要用非托管容器：

```csharp
NativeArray<int> results = new NativeArray<int>(100, Allocator.TempJob);
// ... job 使用 ...
results.Dispose();
```

- `Allocator.Temp`：一帧内用完，不能传给 Job；
- `Allocator.TempJob`：可传给 Job，需在若干帧内 Dispose；
- `Allocator.Persistent`：长期，必须手动释放。

忘记 `Dispose` 会泄漏并触发安全系统报错，这是新手最常见的问题。

### 6.3 安全系统与限制

- Job 里**不能访问 `UnityEngine.Object`**（`Transform`、`GameObject`、`Material` 都不行），因为它们是托管包装 + 原生对象；
- 不能分配托管内存、不能抛异常、不能调用大部分托管 API；
- 用 `[ReadOnly]` 标注只读数据，安全系统才能并行调度；
- 调试时安全系统会检查“是否有 Job 正在写你正在读的数据”，报错比数据竞争好，但也意味着设计要顺着依赖链走。

### 6.4 Burst

`[BurstCompile]` 把 IL 编译成针对目标 CPU 优化的机器码，自动使用 SIMD：

```csharp
[BurstCompile]
public void OnUpdate(ref SystemState state) { ... }
```

限制要记住：

- 不能有托管分配、`try/catch`、`string` 拼接/格式化、`Debug.Log`（部分版本支持有限）；
- 不能调用任意托管库方法；
- 编译耗时增加，首次进入 Play Mode 会明显变慢；
- 出问题时断点很难打，通常先关 Burst 复现，再逐步打开。

## 7. 工作流：Authoring → Baking → 运行时

ECS 项目不是“直接 new 实体”，标准流程是：

```text
1. 场景里放 GameObject / Prefab（Authoring 组件，普通 MonoBehaviour）
2. 放进 SubScene（子场景）
3. 编辑器 Baking：Baker 把 Authoring 数据转成 Entity + Component
4. 烘焙结果存为 entity scene，运行时加载
```

```csharp
public class MoveSpeedAuthoring : MonoBehaviour
{
    public float Speed = 1f;
}

public class MoveSpeedBaker : Baker<MoveSpeedAuthoring>
{
    public override void Bake(MoveSpeedAuthoring authoring)
    {
        Entity entity = GetEntity(TransformUsageFlags.Dynamic);
        AddComponent(entity, new MoveSpeed { Value = authoring.Speed });
    }
}
```

几个版本相关的事实：

- Entities 1.0 起用 `Baker<T>`，0.x 时代的 `ConvertToEntity` / `GameObjectEntity` 已废弃；
- 1.0 把 `Translation`/`Rotation`/`Scale` 合并成 `LocalTransform`，`LocalToWorld` 仍由系统计算；
- `GetEntity(TransformUsageFlags.Dynamic)` 决定是否为该对象生成变换相关组件，标志位选错会导致实体不动或没有渲染。

烘焙的好处是美术和策划继续用 GameObject 摆场景；代价是“改完要重新烘焙”，而且调试时要分清“编辑器里的 GameObject”和“运行时的 Entity”是两层东西。

## 8. 什么时候该用，什么时候不该用

适合：

- 同屏大量同构单位：RTS 士兵、弹幕、群集（boids）、交通流、粒子级模拟；
- 性能瓶颈明确在“每帧遍历几万个对象”的循环上；
- 需要确定性模拟、帧同步、回放（ECS + 定点数在服务端/帧同步项目里常见）；
- 服务器端无渲染的纯逻辑模拟。

不适合：

- UI、少量对象、复杂状态机 + 动画事件驱动的角色；
- 需要 Inspector 实时调参、频繁热改数值的玩法原型；
- 团队不熟、上线时间紧——学习成本和调试成本是真实成本；
- 只有几十个对象，Profiler 显示瓶颈根本不在遍历上。

混合方案更常见：**ECS 做模拟，GameObject 做表现**。

```text
ECS 侧：位置、速度、血量、AI 状态
表现侧：每帧把 LocalToWorld 同步给 Transform，或直接用 instanced 渲染
UI/动画/特效：继续用 GameObject、Animator、ParticleSystem
```

这样既拿到批量计算性能，又不用把整个项目重写成 DOTS。

## 9. 常见误区

- 把“组件化”当 ECS：拆了很多小组件仍然是 MonoBehaviour，不是 ECS；
- 以为上了 ECS 就自动快：结构变更、同步点、拷贝出 chunk 都会抵消收益；
- 在 System 里把组件拷进 `List<T>` 再处理：瞬间退化成“堆上散列访问”，优化白做；
- 每帧 `AddComponent`/`RemoveComponent`：chunk 搬家，越“动态”越慢；
- 在 Job 里碰 `Transform`/`GameObject`：编译或运行期直接报错；
- `NativeArray` 忘了 `Dispose`，或把 `Allocator.Temp` 传给 Job；
- 在 Burst 方法里写 `Debug.Log($"...")`、`try/catch`：编译不过；
- 以为 `SystemBase` 和 `ISystem` 只是写法差异：Burst 支持完全不同；
- 没有 SubScene 就想让场景对象变成实体：没有烘焙就没有 Entity。

## 10. 高频面试问答

### ECS 是什么？三个部分分别负责什么？

> ECS 是“实体-组件-系统”架构：Entity 是身份标识（索引 + 版本），Component 是纯数据（struct，按类型连续存放），System 是批量处理这些数据的逻辑。它把“数据怎么放”和“逻辑怎么跑”分开，从而获得缓存友好和可并行。

### Entity 为什么不是对象？

> Entity 只有 index 和 version 两个整数，没有字段、没有方法、没有引用。它指向 chunk 里的一个位置，销毁后 index 会被复用，靠 version 区分新旧。这样避免了托管对象头和 GC 压力，也避免了悬空引用。

### Component 为什么不能有方法？

> 组件是数据布局的一部分，会被连续拷贝、按 chunk 批量读写、在 Job 里并行访问。方法属于行为，放进组件会破坏“纯数据”的前提，也无法被 Burst 处理。逻辑统一放 System。

### Archetype 和 Chunk 是什么？为什么重要？

> Archetype 是一组组件类型的组合，Chunk 是 16 KiB 的连续内存块，同一 chunk 只放同一 archetype 的实体。查询就是找匹配的 chunk 再遍历。增删组件会换 archetype，意味着数据从旧 chunk 复制到新 chunk，所以结构变更很贵，要尽量用标记组件、`IEnableableComponent` 或 ECB 批量处理。

### 为什么 ECS 快？会一直快吗？

> 快在四点：数据连续（cache 友好）、没有每对象的托管/虚调用、Burst 可向量化、Job 可多核并行。但结构变更、同步点、把数据拷出 chunk、单线程系统都会吃掉收益，必须用 Profiler 验证，不能假设。

### System 的执行顺序怎么控制？

> 靠 `SystemGroup`：默认有 Initialization、Simulation、Presentation 三个组，系统用 `[UpdateInGroup]` 归组，用 `[UpdateBefore]`/`[UpdateAfter]` 调相对顺序。不要依赖代码书写顺序或类名。

### 结构变更（Structural Change）为什么贵？

> 因为要换 chunk：删掉实体、增删组件都会让数据在内存里搬家，还会让正在遍历的查询失效。批量操作要用 `EntityCommandBuffer` 延后到同步点统一执行。

### 什么是同步点（Sync Point）？

> 主线程需要等待 Job 完成才能继续的点，比如 `Complete()`、访问被 Job 写入的数据、执行 ECB。同步点太多会让并行退化成串行，是 ECS 性能调优的重点。

### Job System 和 ECS 是什么关系？Burst 又是什么？

> Job System 是并行调度工具，可以独立使用；ECS 用它把按 chunk 切分的工作分到多核。Burst 是编译器，把带 `[BurstCompile]` 的 C# 编译成 SIMD 机器码。三者常一起用，但不是同一个东西。

### ECS 里怎么做“对象池”？

> 传统对象池是为避免 `Instantiate/Destroy`；ECS 里创建/销毁实体本身也是结构变更，所以思路变成：预创建一批实体并用 `IEnableableComponent` 或标记组件控制启用，或者用 `EntityCommandBuffer` 批量创建/销毁，减少逐帧结构变更。不是把 GameObject 池原样搬过来。

### ECS 怎么和 UI、动画、音频配合？

> 通常走混合方案：ECS 负责模拟（位置、状态、伤害结算），表现层仍用 GameObject/Animator/UI，每帧把 `LocalToWorld` 同步过去；或者用 Entities Graphics 做 instanced 渲染。UI 和动画事件不适合塞进 ECS。

### 什么项目不该用 ECS？

> 对象少、玩法以状态机和动画事件为主、需要频繁在 Inspector 调参、团队没有 DOTS 经验、工期紧的项目。先用 Profiler 确认瓶颈在“海量对象遍历”，再考虑迁移。

### DOTS 现在能用吗？版本要注意什么？

> 能用。Entities 1.0 起支持 Unity 2022.3 LTS，API 相比 0.x 变化很大（`Baker` 取代 `ConvertToEntity`，`LocalTransform` 合并了位移旋转缩放，`IEnableableComponent`、`SystemAPI` 都是 1.x 的内容）。安装要装 `com.unity.entities` 及其依赖，工程 API 兼容级别需要 `.NET Standard 2.1`。不同小版本仍有差异，回答时最好说明“以项目实际安装版本为准”。

## 11. 面试回答模板

> ECS 是把数据和行为分开的架构：Entity 只是索引加版本的 ID，Component 是只含数据的 struct 并按类型连续存放，System 批量遍历匹配的实体做计算。Unity 里的实现是 Entities 包，配合 Job System 做并行、Burst 做 SIMD 编译，合称 DOTS。它快的核心是缓存友好、没有每对象的托管调用、可向量化、可多核；代价是结构变更要搬 chunk、同步点会打断并行、调试和上手成本高。工程上通常用混合方案：ECS 跑大量同构单位的模拟，GameObject 负责表现和 UI。判断要不要用，看 Profiler 里瓶颈是不是“海量对象逐帧遍历”，而不是看技术新不新。

一句话记忆：

> Entity 是 ID，Component 是数据，System 是循环；快的根源是连续内存，贵的根源是结构变更。

## 12. 和已有专题的关系

- 对象池（`Unity对象池面试总结.md`）：ECS 里“池”的语义变了，重点从复用 GameObject 变成减少结构变更；
- 渲染与性能优化（`Unity渲染与性能优化面试总结.md` 第 8 节）：Job/Burst 的适用范围和限制在那篇里也有，可以和本篇对照看；
- 架构与设计模式（`Unity架构与设计模式面试总结.md`）：ECS 是“组合优于继承”的极端形式，但把“数据与行为分离”推到了架构层；
- 工程化打包（`Unity工程化打包与项目经验面试总结.md`）：AOT、裁剪、link.xml 同样影响 DOTS 包和 Burst 编译。

## 参考资料

- [Unity Entities 1.0 手册（Entities overview）](https://docs.unity3d.com/Packages/com.unity.entities@1.0/manual/index.html)
- [Unity Manual：Managed code stripping](https://docs.unity3d.com/2022.3/Documentation/Manual/ManagedCodeStripping.html)
- [Unity Manual：IL2CPP Overview](https://docs.unity3d.com/2022.3/Documentation/Manual/IL2CPP.html)
- [DOTS 官方示例与指南（EntityComponentSystemSamples）](https://github.com/Unity-Technologies/EntityComponentSystemSamples)
