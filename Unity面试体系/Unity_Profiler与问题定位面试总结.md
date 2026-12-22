# Unity Profiler 与问题定位面试总结

## 1. 优化的正确流程

```text
复现问题
→ 设定目标帧率和设备
→ 采集 Profiler 数据
→ 找到最重模块和调用栈
→ 提出单一假设
→ 修改并重新测量
→ 在目标设备验证
```

不要先凭感觉改代码，再寻找数据证明。

## 2. 帧预算

```text
60 FPS ≈ 16.67 ms/帧
30 FPS ≈ 33.33 ms/帧
90 FPS ≈ 11.11 ms/帧
```

CPU 和 GPU 是流水工作的，实际帧率由较慢的一侧及同步等待共同决定。

## 3. 常用 Profiler 模块

- CPU Usage：脚本、物理、动画、GC、渲染提交；
- GPU Usage：GPU 各渲染阶段耗时；
- Rendering：Batch、SetPass、Draw Call、三角形；
- Memory：托管、纹理、Mesh、音频等趋势；
- Physics：物理对象和模拟开销；
- UI：布局、Batch 和重建；
- Audio：音源、CPU 和内存。

## 4. Hierarchy 与 Timeline

- Hierarchy：按调用聚合，适合快速寻找耗时函数；
- Timeline：查看主线程、渲染线程和 Job 的时间关系、等待与并行情况。

`Self Time` 是函数自身耗时，`Total Time` 包含子调用耗时。

## 5. GC.Alloc 定位

在 CPU Usage 的 Hierarchy 中查看 `GC.Alloc`，开启 Allocation Call Stacks 可以定位分配调用链。

Deep Profile 会记录更多脚本调用，但有较大额外开销，可能改变原本性能表现，应按需短时间使用。

## 6. 真机分析

Editor 运行包含 EditorLoop 和编辑器窗口开销，不能代替目标设备数据。

推荐：

```text
Development Build
→ Autoconnect Profiler 或连接设备
→ 在真实玩法和目标画质下采样
```

移动端还应使用平台工具分析 GPU、温度、功耗和内存限制。

## 7. Frame Debugger 与 Memory Profiler

- Frame Debugger：逐步查看一帧绘制、材质切换和合批情况；
- Memory Profiler：抓取内存快照，比较对象数量、资源大小和引用链；
- Profile Analyzer：比较多个帧或两次采样的统计差异。

## 8. 常见 Profiler 标记理解

- `GC.Alloc`：托管分配；
- `GC.Collect`：垃圾回收；
- `Physics.Simulate`：物理模拟；
- `Camera.Render`：相机渲染；
- `Gfx.WaitForPresent...`：可能是等待 GPU、VSync 或帧限制，需要结合其他线程和 GPU 数据判断；
- `WaitForTargetFPS`：常与帧率限制/VSync 等待有关，不一定是性能问题。

不要只凭一个 Marker 名称下结论。

## 9. 高频面试题

1. 怎样定位一帧突然卡顿？
2. Hierarchy 和 Timeline 有什么区别？
3. Self Time 与 Total Time 有什么区别？
4. 为什么最终要真机 Profile？
5. Deep Profile 有什么副作用？
6. 怎样定位 GC.Alloc？
7. Frame Debugger 与 GPU Profiler 的用途？
8. 怎样判断 CPU 或 GPU 瓶颈？

## 面试回答模板

> 我会先在目标设备上复现并确定帧预算，再用 CPU、GPU、Rendering 和 Memory 模块缩小范围。CPU Hierarchy 适合找聚合热点，Timeline 用于查看线程关系和等待，GC.Alloc 通过调用栈定位，渲染问题结合 Frame Debugger，内存问题使用 Memory Profiler 快照。优化后用相同场景重新测量，并在目标平台验证结果。

## 参考资料

- [Unity Profiler 概览](https://docs.unity3d.com/ru/current/Manual/Profiler.html)
- [目标平台性能分析](https://docs.unity3d.com/2022.2/Documentation/Manual/profiler-profiling-applications.html)
