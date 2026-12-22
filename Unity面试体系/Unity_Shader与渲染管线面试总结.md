# Unity Shader 与渲染管线面试总结

## 1. Mesh、Material、Shader 与 Texture

```text
Mesh       提供顶点、法线、UV 和三角形
Shader     定义如何处理顶点、光照和像素
Material   保存 Shader 及其参数
Texture    提供颜色、法线、遮罩等采样数据
Renderer   把 Mesh 与 Material 提交给渲染管线
```

Material 不是 Shader 本身；它是某个 Shader 的一组参数实例。

## 2. 三种常见渲染管线

- Built-in Render Pipeline：传统内置管线；
- URP：面向较广平台和可扩展渲染功能；
- HDRP：面向高端硬件和高保真画面。

项目通过 Render Pipeline Asset 选择 SRP。不同管线的 Shader、材质和功能并非天然兼容，切换管线通常需要材质升级、替换 Shader，并重新验证光照和后处理。

## 3. 顶点与片元阶段

简化流程：

```text
模型顶点
→ 顶点着色阶段：坐标变换、顶点数据处理
→ 光栅化：三角形覆盖到屏幕像素
→ 片元着色阶段：纹理采样、光照、最终颜色
→ 深度测试与混合
→ 帧缓冲
```

常见坐标空间：模型空间、世界空间、观察空间和裁剪空间。顶点位置需要逐步变换，法线也要使用正确矩阵和空间，否则光照方向会错误。

## 4. 不透明与透明渲染

不透明物体通常写入深度，便于遮挡和早期深度测试。透明物体通常启用 Blend、往往不写深度，并依赖排序，因此容易出现：

- 半透明物体之间排序错误；
- 大面积重叠造成 Overdraw；
- 透明阴影、深度和后处理表现不一致。

Render Queue 决定大类渲染顺序，但不能单独解决所有透明排序问题。能用裁剪的硬边材质可考虑 Alpha Clipping；真正半透明效果要控制层数和屏幕覆盖。

## 5. PBR 常见参数

- Base Color / Albedo：基础颜色；
- Normal Map：改变表面光照法线，不增加几何轮廓；
- Metallic：金属程度；
- Smoothness / Roughness：高光集中或粗糙程度；
- Emission：自发光颜色；
- Occlusion：局部环境遮蔽。

Normal Map 能改善光照细节，但不会真正改变模型轮廓，也不能替代需要明显侧影变化的几何体。

## 6. ShaderLab、HLSL 与 Shader Graph

- ShaderLab：Unity 描述 SubShader、Pass、Tags 和渲染状态的结构；
- HLSL：实现顶点、片元及其他 GPU 程序；
- Shader Graph：用节点生成 Shader，适合快速制作和可视化协作。

Shader Graph 并不代表没有性能成本。最终仍要关注生成的 Pass、纹理采样、分支、变体、透明 Overdraw 和目标平台。

## 7. 材质实例与参数覆盖

```csharp
private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
private readonly MaterialPropertyBlock block = new();

private void SetColor(Renderer target, Color color)
{
    target.GetPropertyBlock(block);
    block.SetColor(ColorId, color);
    target.SetPropertyBlock(block);
}
```

- `renderer.material` 可能创建该 Renderer 专用的材质实例；
- `renderer.sharedMaterial` 指向共享材质，修改会影响其他使用者；
- `MaterialPropertyBlock` 可在不复制整份材质的情况下覆盖实例参数。

`MaterialPropertyBlock` 适合共享材质下的逐实例参数，也可配合某些 GPU Instancing 方案；但它会让对应 Renderer 不兼容 SRP Batcher。因此不能把它当成所有渲染管线中的固定最优解，应根据对象数量、Shader 和批处理方式使用 Frame Debugger、Profiler 实测。

## 8. Shader 变体与性能

关键字、灯光、阴影、雾和功能开关可能组合成大量 Shader Variants，影响构建大小、编译时间和运行时加载。

常见优化：

- 限制不必要的关键字组合；
- 剥离项目不会使用的变体；
- 减少纹理采样、高成本数学和动态分支；
- 为移动端控制精度、透明层数和阴影；
- 配合 SRP Batcher、GPU Instancing 和共享材质；
- 在目标 GPU 上测量，而不是只看 Shader 代码行数。

## 9. 高频面试题

1. Mesh、Material、Shader、Texture 分别是什么？
2. Built-in、URP 和 HDRP 的关系是什么？
3. 顶点着色器与片元着色器分别做什么？
4. 模型空间、世界空间和裁剪空间有什么区别？
5. 为什么透明物体容易出现排序和 Overdraw 问题？
6. Normal Map 是否改变模型几何？
7. `material`、`sharedMaterial` 和 `MaterialPropertyBlock` 有什么区别？
8. Shader 变体为什么会膨胀？

## 面试回答模板

> Mesh 提供几何数据，Shader 定义 GPU 如何处理顶点和像素，Material 保存 Shader 参数，Texture 是被采样的数据。Unity 可使用 Built-in、URP 或 HDRP，不同管线的 Shader 和功能需要适配。渲染中要理解坐标变换、深度、混合、Render Queue 和透明 Overdraw；性能上关注 Pass、采样、分支、变体与材质状态切换。单对象参数优先考虑 MaterialPropertyBlock，共享材质修改和 renderer.material 实例化都要谨慎，并用 Frame Debugger 和真机 Profiler 验证。

## 参考资料

- [设置渲染管线资源](https://docs.unity3d.com/6000.1/Documentation/Manual/srp-setting-render-pipeline-asset.html)
- [Material 与 Shader](https://docs.unity3d.com/es/2021.1/Manual/materials-introduction.html)
- [Render Queue](https://docs.unity3d.com/ja/current/ScriptReference/Rendering.RenderQueue.html)
- [URP 中 MaterialPropertyBlock 与 SRP Batcher 的关系](https://docs.unity3d.com/ja/6000.0/Manual/SRPBatcher-Incompatible.html)
