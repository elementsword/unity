# Unity GC 与内存管理面试总结

## 1. Unity 中的内存类型

面试中至少要区分：

- 托管内存：C# 对象、字符串、数组和集合，由 GC 管理；
- Unity Native 内存：纹理、Mesh、AudioClip、UnityEngine.Object 对应的原生对象；
- GPU 内存：纹理、缓冲区、RenderTexture 等显存资源；
- 栈与临时 Native 容器：方法调用状态、Job 使用的 NativeArray 等。

GC 只负责托管堆，不会自动替你释放所有 Unity 原生和 GPU 资源。

## 2. GC.Alloc 与 GC.Collect

- `GC.Alloc`：本帧在托管堆上产生了新分配；
- `GC.Collect`：垃圾收集器扫描并回收不可达对象。

频繁分配会让托管堆增长，并增加垃圾回收出现和耗时波动的风险。目标不是“永远不能分配”，而是避免在高频关键路径制造不必要分配。

增量 GC 会把部分回收工作分散到多帧，通常可以降低单次卡顿峰值，但不会消除分配，也不保证完全没有尖峰。根本措施仍是定位高频分配、减少临时对象，并在目标设备上验证。

## 3. 常见分配来源

- 每帧 `new` 数组、List、Dictionary；
- 字符串拼接和频繁格式化；
- LINQ；
- 装箱；
- 捕获变量的 Lambda 和闭包；
- 每次创建协程和部分 YieldInstruction；
- 返回新数组的 API；
- `Instantiate/Destroy` 产生的对象和生命周期成本。

```csharp
// 高频字符串分配
scoreText.text = "Score: " + score;
```

UI 只在数值变化时刷新，比每帧重复赋值更重要。

## 4. 优化方法

- 缓存组件和长期对象；
- 复用 List、数组和 StringBuilder；
- 使用对象池；
- 避免高频 LINQ 和闭包；
- 使用 NonAlloc 物理查询或复用结果缓冲区；
- 将不必每帧执行的逻辑降频；
- 在目标设备上用 Profiler 验证。

不要为了避免微小分配把代码变得不可维护，优化必须针对真实热点。

## 5. UnityEngine.Object 的释放

C# 引用离开作用域不等于 Unity 原生对象立即销毁：

```csharp
Destroy(texture);
Destroy(gameObject);
```

AssetBundle 和 Addressables 还需要正确释放 Bundle、资源句柄和依赖引用。

`Resources.UnloadUnusedAssets()` 和 `GC.Collect()` 都可能产生明显 CPU 开销，不应在普通游戏帧中随意调用。

## 6. 常见“内存泄漏”来源

- 静态集合长期保存场景对象；
- 长生命周期发布者持有事件订阅者；
- Addressables 句柄未 Release；
- AssetBundle 和加载资源未释放；
- RenderTexture、Texture、Mesh 等动态资源未 Destroy；
- NativeArray 等 NativeContainer 未 Dispose；
- 对象池最大容量失控。

## 7. Memory Profiler

常见工具：

- CPU Usage：查看每帧 `GC.Alloc` 和调用栈；
- Memory 模块：观察托管、纹理、Mesh 等总体趋势；
- Memory Profiler 包：抓取快照并比较对象、引用链和内存增长。

Editor 数据会受到编辑器自身影响，最终应在目标设备 Development Build 上验证。

## 8. 高频面试题

1. GC 管理哪些内存？
2. GC.Alloc 与 GC.Collect 分别表示什么？
3. 哪些 C# 写法容易产生分配？
4. 为什么对象池能降低 GC 压力？
5. Destroy 与 C# 引用置 null 有什么区别？
6. 事件为什么可能造成对象无法释放？
7. NativeArray 为什么需要 Dispose？
8. 怎样定位内存持续增长？

## 面试回答模板

> Unity 内存需要区分托管堆、Unity 原生内存和 GPU 资源。GC 只自动管理托管对象，高频字符串、集合、LINQ、闭包和装箱会形成 GC.Alloc；UnityEngine.Object、Addressables 句柄和 NativeContainer 仍需按各自生命周期释放。优化时先在目标设备通过 CPU Profiler 和 Memory Profiler 找到分配及引用链，再使用缓存、复用、对象池和降频处理。

## 参考资料

- [Unity 托管内存](https://docs.unity3d.com/jp/current/Manual/performance-managed-memory-introduction.html)
- [追踪 GC 分配](https://docs.unity3d.com/jp/current/Manual/performance-track-garbage-collection.html)
