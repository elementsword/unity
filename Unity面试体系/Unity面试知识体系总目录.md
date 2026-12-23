# Unity 面试知识体系总目录

本目录整理了通用 Unity 客户端岗位最重要的面试内容，共 27 个专题；部分专题另有补充文档。

> 建议先理解原理并能结合项目举例，不要只背 API 和标准答案。

## 第一阶段：初级岗位必会

### 1. C# 基础

[Unity C# 基础面试总结](Unity_CSharp基础面试总结.md)

[Unity C# 常用集合与 LINQ](Unity_CSharp常用集合与LINQ.md)

[Unity C# 委托、Action、Func 与 event](Unity_CSharp委托Action与Event.md)

[Unity C# 泛型与 C++ 模板区别](Unity_CSharp泛型与C++模板区别.md)

[Unity C# 值类型、引用类型与装箱](Unity_CSharp值类型引用类型与装箱.md)

[Unity C# 空值与异常处理](Unity_CSharp空值与异常处理.md)

[Unity C# 反射与特性](Unity_CSharp反射与特性.md)

重点：值类型与引用类型、继承、集合、委托事件、泛型、序列化、GC、async、反射与特性。

### 2. 组件系统

[Unity 组件系统面试总结](Unity组件系统面试总结.md)

重点：GameObject、Component、MonoBehaviour、组件通信、组合与继承。

### 3. 生命周期

[Unity 生命周期面试文档](Unity生命周期面试文档.md)

重点：Awake、OnEnable、Start、三种 Update、OnDisable、OnDestroy。

### 4. 协程

[Unity 协程面试总结](Unity协程面试总结.md)

重点：IEnumerator 状态机、MoveNext、Current、yield、StartCoroutine、嵌套和停止。

### 5. UniTask 异步编程

[Unity UniTask 面试总结](Unity_UniTask面试总结.md)

重点：async/await 状态机、PlayerLoop、Forget、CancellationToken、资源异步加载、主线程与后台线程、异常、超时和并发组合。

### 6. Prefab 与 ScriptableObject

[Unity Prefab 与 ScriptableObject 面试总结](Unity_Prefab与ScriptableObject面试总结.md)

重点：实例、Override、Apply/Revert、Variant、Nested Prefab、配置与运行时数据。

### 7. 坐标、向量与四元数

[Unity 坐标、向量与四元数面试总结](Unity坐标向量与四元数面试总结.md)

重点：世界/局部坐标、点积、叉积、Quaternion、Lerp、MoveTowards、deltaTime。

### 8. 物理系统

[Unity 物理系统面试总结](Unity物理系统面试总结.md)

重点：Rigidbody、Collider、Trigger、FixedUpdate、ForceMode、Raycast、穿墙和 Layer。

## 第二阶段：完整玩法开发

### 9. 输入系统

[Unity 输入系统面试总结](Unity输入系统面试总结.md)

重点：旧 Input、新 Input System、Action、Binding、Action Map、输入缓冲。

### 10. 动画系统

[Unity 动画系统面试总结](Unity动画系统面试总结.md)

重点：Animator、Transition、Trigger、Blend Tree、Root Motion、Layer、Avatar Mask。

### 11. 相机与 Cinemachine

[Unity 相机与 Cinemachine 面试总结](Unity相机与Cinemachine面试总结.md)

重点：投影模式、坐标转换、LateUpdate 跟随、抖动、Cinemachine 和多相机成本。

### 12. 音频系统

[Unity 音频系统面试总结](Unity音频系统面试总结.md)

重点：AudioSource、AudioListener、2D/3D、AudioMixer、加载方式、音效池和性能。

### 13. UGUI

[Unity UGUI 面试总结](Unity_UGUI面试总结.md)

重点：Canvas、RectTransform、Anchor、Pivot、适配、EventSystem、Canvas 重建。

### 14. 场景与资源加载

[Unity 场景与资源加载面试总结](Unity场景与资源加载面试总结.md)

重点：同步/异步、Single/Additive、DontDestroyOnLoad、资源路径、Addressables 句柄。

### 15. 对象池

[Unity 对象池面试总结](Unity对象池面试总结.md)

重点：Get、Release、状态重置、重复归还、ObjectPool<T>。

### 16. 数据保存与配置

[Unity 数据保存与配置面试总结](Unity数据保存与配置面试总结.md)

重点：PlayerPrefs、JSON、persistentDataPath、可靠写入、版本迁移和数据可信性。

### 17. AI 与 NavMesh

[Unity AI 与 NavMesh 面试总结](Unity_AI与NavMesh面试总结.md)

重点：感知、状态机、NavMeshSurface、Agent、Obstacle、Link、寻路性能。

## 第三阶段：中级性能与工程化

### 18. GC 与内存管理

[Unity GC 与内存管理面试总结](Unity_GC与内存管理面试总结.md)

重点：托管/原生/GPU 内存、GC.Alloc、泄漏、资源释放和 Memory Profiler。

### 19. Profiler 与问题定位

[Unity Profiler 与问题定位面试总结](Unity_Profiler与问题定位面试总结.md)

重点：帧预算、CPU/GPU、Hierarchy、Timeline、真机分析和优化闭环。

### 20. Shader 与渲染管线

[Unity Shader 与渲染管线面试总结](Unity_Shader与渲染管线面试总结.md)

重点：Mesh/Material/Shader、渲染管线、顶点与片元、透明、PBR、材质实例和变体。

### 21. 渲染与性能优化

[Unity 渲染与性能优化面试总结](Unity渲染与性能优化面试总结.md)

重点：Draw Call、Batching、GPU Instancing、SRP Batcher、LOD、Overdraw、资源规格。

### 22. 架构与设计模式

[Unity 架构与设计模式面试总结](Unity架构与设计模式面试总结.md)

重点：组合、依赖方向、单例、观察者、状态机、工厂、MVC/MVP、asmdef。

### 23. AssetBundle 资源热更新

[Unity 资源热更新面试总结](Unity资源热更新面试总结.md)

重点：版本清单、Hash、增量下载、依赖、校验、缓存、卸载和回滚。

### 24. Lua 代码热更新

[Unity Lua 代码热更新面试总结](Unity_Lua代码热更新面试总结.md)

[Unity xLua 核心面试知识点](Unity_xLua核心面试知识点.md)

重点：Lua 模块与作用域、table 引用与拷贝、metatable 与 `__index`、闭包与 upvalue、异常处理、Lua GC、Lua 虚拟机、Hotfix、自定义 Loader、跨语言调用和回滚。

> Lua 热更新偏向特定项目和岗位，不是所有初级 Unity 岗位的必考项。

### 25. 工程化、打包与项目经验

[Unity 工程化、打包与项目经验面试总结](Unity工程化打包与项目经验面试总结.md)

重点：目录、asmdef、Git/meta、Mono/IL2CPP、AOT、裁剪、真机、自动构建和项目表达。

## 第四阶段：方向性专项

### 26. ECS 与 DOTS

[Unity ECS 与 DOTS 面试总结](Unity_ECS与DOTS面试总结.md)

重点：Entity/Component/System、Archetype 与 Chunk、结构变更与同步点、Job System、Burst、SubScene 烘焙、与 GameObject 的混合方案和适用边界。

> ECS 属于方向性专项：通用客户端岗位先掌握前 25 个核心主题，再用本篇应对“了解 DOTS 吗”“ECS 为什么快”这类追问。

### 27. 编辑器工具链

[Unity 编辑器工具链面试总结（概念级）](Unity_编辑器工具链面试总结.md)

[Unity 编辑器工具链：从零实操](Unity_编辑器工具链_从零实操.md)（五个入口的完整代码、操作步骤与验收清单）

[Unity 编辑器工具链：机制与问答补遗](Unity_编辑器工具链_问答与机制.md)（对象关系、Undo 记录与组、Prefab 覆盖表、OnSceneGUI、AssetDatabase、mipmap/PPU）

重点：MenuItem、EditorWindow、CustomEditor、PropertyDrawer、AssetPostprocessor 五个入口，SerializedObject 与 Undo、AssetDatabase 与导入管线、Editor 程序集隔离、批处理构建和常见坑。

> 社招常问“做过工具吗”。概念级能答清“有哪些入口、解决什么问题”即可；配一个真实工具案例更好，没做过就照《从零实操》跑一遍五个入口，细节追问查《机制与问答补遗》。

## 推荐学习顺序

```text
C#基础
→ 组件系统
→ 生命周期
→ 协程
→ UniTask
→ Prefab与ScriptableObject
→ 坐标数学
→ 物理
→ 输入、动画、相机、音频、UGUI
→ 场景资源、对象池、存档
→ GC与Profiler
→ Shader与渲染性能
→ 架构、热更新和工程化
→（方向性）ECS 与 DOTS
→（方向性）编辑器工具链
```

## 面试准备检查表

每个主题至少做到：

- 能用自己的话解释核心概念；
- 能写出一个最小代码示例；
- 能说出一个常见错误；
- 能结合自己的项目说明使用场景；
- 能解释方案的缺点和替代方式；
- 性能问题能说明如何使用 Profiler 验证。

## 岗位相关扩展

下面内容是否需要深入，取决于岗位方向：

- 网络同步、预测与回滚；
- 自定义 Render Feature、后处理和渲染管线源码扩展；
- DOTS、ECS、Job System 与 Burst（见专题 26）；
- Editor 工具、资源导入流水线和自动化测试（见专题 27）；
- Timeline、Playable 和过场系统；
- XR、Web、小游戏或主机平台专项；
- 商业 SDK、支付、广告和数据分析。

这些属于方向性专项。通用客户端面试应先掌握前面的 25 个核心主题。

## 附录

- [Unity 名词速查（地形 / 资产 / 编辑器）](Unity_名词速查.md)：Terrain、TerrainData、TerrainLayer、Material、Shader、PPU、mipmap、SerializedObject、Undo 组等名词的一句话解释与常见坑。
- [Unity 地形生成代码笔记](Unity_地形生成代码笔记.md)：TerrainGenerator 逐段理解——BuildHeights / FBM / blend / Lerp、BuildSplat 坡度与草岩权重、TerrainLayer 字段、法线贴图导入、可调参数与常见错误。**状态：Terrain 概念基本理解（2026-12-22）；代码细节待复习**。
- [Unity 四元数与万向节锁（学习笔记）](Unity_四元数与万向节锁_学习笔记.md)：**状态：未理解（2026-12-22）**——已验证的数值事实、已会用 API、未想通的点、解释尝试与视频链接。
- [Unity Shader 入门（学习笔记）](Unity_Shader入门_学习笔记.md)：**状态：未理解（2026-12-22）**——Shader 是什么、渲染流程、最小 URP Shader、光照模型、高频概念、性能与面试题。
- [Unity 灯光与粒子系统（学习笔记）](Unity_灯光与粒子系统_学习笔记.md)：**状态：没学过（2026-12-22）**——Light 点光源（type/color/intensity/range）与 ParticleSystem 的 main / emission / shape 模块。
- [Unity Mesh 与 Renderer（学习笔记）](Unity_Mesh与Renderer_学习笔记.md)：**状态：没学过 / 待学（2026-12-22 整理）**——Mesh / MeshFilter / MeshRenderer / SkinnedMeshRenderer / Material / Shader / Texture 的关系，Mesh 数据、submesh、sharedMesh 与 mesh 的坑、视频推荐。
- [Unity 渲染管线与 Mesh 概念（浅学笔记）](Unity_渲染管线与Mesh概念_学习笔记.md)：**状态：浅学（2026-12-23）**——Built-in / URP / HDRP / SRP 对比、必须知道的 Mesh 名词（顶点 / 三角形 / 法线 / UV / 切线）、渲染过程与光照概念。
