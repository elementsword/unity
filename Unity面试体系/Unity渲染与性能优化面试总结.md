# Unity 渲染与性能优化面试总结

## 1. 先判断 CPU 还是 GPU 瓶颈

```text
CPU：脚本、物理、动画、渲染提交、GC
GPU：顶点、像素、阴影、后处理、带宽和 Overdraw
```

优化前必须先测量。降低分辨率后帧率明显提升，通常提示 GPU/填充率相关；脚本或渲染线程耗时高则更可能是 CPU 侧问题，但最终仍以 Profiler 和平台 GPU 工具为准。

## 2. Draw Call 与 SetPass

Draw Call 是 CPU 向 GPU 提交一次绘制工作。材质和渲染状态频繁变化会增加状态切换成本。

减少方式包括：

- 使用合适的材质和纹理图集；
- Static/Dynamic Batching；
- GPU Instancing；
- SRP Batcher；
- 合并合适的 Mesh；
- 减少不必要的相机和渲染 Pass。

不能只追求 Draw Call 数量，合并可能增加内存、失去细粒度剔除或增加 CPU 工作。

## 3. Batching 与 Instancing

- Static Batching：适合不移动的静态对象，会增加一定内存；
- Dynamic Batching：对满足条件的小型动态 Mesh 进行 CPU 侧处理，现代项目收益取决于管线和平台；
- GPU Instancing：一次绘制大量相同 Mesh/Material 的实例；
- SRP Batcher：减少兼容 Shader 的 CPU 材质状态设置成本，不等同于简单合并所有 Draw Call。

## 4. 剔除与 LOD

- Frustum Culling：相机视锥外不渲染；
- Occlusion Culling：被其他物体完全遮挡时不渲染；
- LOD Group：远处使用更低面数模型；
- Culling Mask：相机不渲染无关 Layer。

LOD 会增加资源和切换管理成本，适合屏幕占比变化明显的复杂模型。

## 5. Overdraw 与透明物体

同一像素被重复绘制称为 Overdraw。大量半透明 UI、粒子和叠层特效会消耗填充率。

优化思路：

- 减少大面积透明层叠；
- 控制粒子数量和屏幕覆盖；
- 裁剪 Sprite 透明边缘；
- 降低低端设备分辨率或后处理质量；
- 使用 Frame Debugger/Overdraw 视图检查。

## 6. 纹理、模型和 Shader

- 根据平台设置纹理压缩和最大尺寸；
- 不需要读写的资源关闭 Read/Write；
- 合理控制 Mipmap；
- Mesh 减面并移除不需要的顶点属性；
- 控制 Shader 变体数量；
- 减少实时阴影距离、级联和高成本灯光；
- 避免为每个对象创建独立材质实例。

访问 `renderer.material` 可能为该 Renderer 实例化一份材质，频繁访问或不清理会产生额外内存。`sharedMaterial` 返回共享资源，修改它会影响所有引用该材质的对象，甚至可能改到项目资源。`MaterialPropertyBlock` 可以覆盖逐实例参数并避免复制整份材质，但会让该 Renderer 不兼容 SRP Batcher；是否使用应结合 GPU Instancing、对象数量和目标管线实测。

## 7. UI 与粒子

- 静态和高频变化 UI 合理拆分 Canvas；
- 长列表使用对象池；
- 减少布局重算；
- 控制粒子最大数量、碰撞和透明覆盖；
- 不可见特效及时停止或回收。

## 8. Jobs、Burst 与 DOTS

Job System 将适合并行的数据计算调度到工作线程；Burst 可以优化受支持的高性能 C# 代码。它们适合大量独立数据计算，但不能把所有 MonoBehaviour 代码简单搬过去，也不能随意在 Job 中访问 UnityEngine.Object。

## 9. 高频面试题

1. Draw Call 是什么？
2. Static Batching 与 GPU Instancing 有什么区别？
3. SRP Batcher 解决什么问题？
4. Overdraw 为什么影响移动端？
5. LOD 与遮挡剔除有什么区别？
6. 怎样判断 CPU Bound 与 GPU Bound？
7. 纹理和阴影有哪些常见优化点？
8. renderer.material 为什么可能产生额外材质？

## 面试回答模板

> Unity 性能优化应先在目标设备确定 CPU 或 GPU 瓶颈。CPU 侧关注脚本、物理、动画、GC 和渲染提交，GPU 侧关注像素填充、透明 Overdraw、Shader、阴影和后处理。Draw Call 可以通过合批、GPU Instancing 和合理材质降低，同时结合 LOD、剔除、纹理压缩和质量分级。每次修改后都要重新测量，避免用增加内存或复杂度换取没有收益的优化。

## 参考资料

- [Unity Draw Call Batching](https://docs.unity3d.com/cn/2023.2/Manual/DrawCallBatching.html)
