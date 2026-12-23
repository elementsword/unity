# Unity 渲染管线与 Mesh 概念（浅学笔记）

> **状态：浅学（2026-12-23 整理）**——先把名词和整体图景认识一遍，不深入原理。
> 配套：`Unity_Mesh与Renderer_学习笔记.md`、`Unity_Shader入门_学习笔记.md`、`Unity_Shader与渲染管线面试总结.md`

## 1. Unity 的渲染管线一览

```text
SRP（Scriptable Render Pipeline）—— 可编程渲染管线框架
├─ URP（Universal Render Pipeline）—— 通用
├─ HDRP（High Definition Render Pipeline）—— 高清
└─ 自定义 SRP（自己写）

Built-in Render Pipeline —— 老的内置管线（不属于 SRP）
```

| | Built-in（内置） | URP（通用） | HDRP（高清） |
|---|---|---|---|
| 年龄 | 老 | 新（2019 起主流） | 新 |
| 面向 | 已过时但教程多 | 移动端、中低端、跨平台 | 高端 PC / 主机 |
| 画质 | 中等 | 中上 | 很高（PBR、体积光、光追） |
| 性能 | 一般 | **好** | 重 |
| 扩展渲染流程 | 基本不能 | ✅ Renderer Feature / 自定义 Pass | ✅ 很强 |
| Shader 写法 | CG / Surface Shader | HLSL（URP 库）+ Shader Graph | HLSL + Shader Graph |
| 后处理 | Post Processing Stack v2 | Volume 框架 | Volume 框架 |
| 适合 | 老项目、小 Demo | 手游、独立游戏、VR、一般 3D | 3A、建筑可视化、高画质演示 |

**SRP 是可编程的渲染管线**：渲染流程写在 C# + Shader 里，可以改（写自己的 RenderPipelineAsset、Renderer、RenderPass）。Built-in 的流程写死在引擎里，只能加 CommandBuffer / OnRenderImage 之类的小补丁。

### 怎么知道项目用哪条

```text
Edit > Project Settings > Graphics
  → Scriptable Render Pipeline Settings：
      为空         → Built-in
      有 URP Asset → URP
      有 HDRP Asset→ HDRP
```

RPGDemo 和 Chaos Kitchen 都是 **URP 14.0.12**（Unity 2022.3）。

### 不管哪条管线，流程大体相同

```text
剔除 Culling → 排序 → 顶点着色 → 光栅化 → 片元着色
→ 深度测试 / 模板测试 / 混合 → 后处理 → 输出屏幕
```

主要区别是：光照和阴影怎么算（Forward / Deferred / Forward+）、后处理怎么做、能不能改。

### 会考的管线概念

| 概念 | 一句话 |
|---|---|
| Forward / Deferred | 光照放在前面逐物体算 / 先存 G-Buffer 再统一算 |
| Renderer Feature | URP 的扩展点（自己加 Pass：描边、水、后处理） |
| SRP Batcher | SRP 的批处理；要求材质变量放在 `UnityPerMaterial` 的 CBUFFER 里 |
| Volume | URP/HDRP 的后处理容器（Bloom、Tonemapping、Depth of Field…） |
| Shader Graph | 节点图生成 shader |
| 管线切换 | 不兼容：材质 shader 要换、自定义 shader 要重写、后处理要重配 |

### 面试一句话

> Built-in 是老的写死流程；URP 和 HDRP 都基于 SRP（可编程）。URP 面向性能和移动端，HDRP 面向高画质 PC/主机。切换管线要换 shader、重配后处理。

## 2. 必须知道的 Mesh 概念

| 名词 | 人话 |
|---|---|
| **顶点 Vertex** | 空间里的一个点 `(x, y, z)`，单位米，在模型空间（以物体自身原点为参照） |
| **三角形 Triangle** | 由 3 个顶点组成；GPU 只会画三角形，所以“形状” = 一堆三角形 |
| **索引 Index** | `triangles` 数组里存的顶点编号（每 3 个 = 一个三角形） |
| **法线 Normal** | 顶点“朝外”的单位向量；光照算 `dot(法线, 光方向)` 决定亮暗 |
| **切线 Tangent** | 表面上的“横向”方向，和法线一起定义切线空间（法线贴图用） |
| **UV** | 贴图坐标（0~1）：模型上的点去贴图的哪个位置取颜色 |
| **顶点色** | 每个顶点带的颜色，shader 可用 |
| **子网格 submesh** | Mesh 里的三角形分组，每组一个材质 → `sharedMaterials` 是数组 |
| **包围盒 Bounds** | 包住 Mesh 的盒子，剔除/检测用 |

### 顶点数据里还有

```text
position (x,y,z)  —— 位置
normal            —— 表面朝向（光照用）
uv                —— 贴图坐标
tangent           —— 切线（法线贴图用）
color             —— 顶点色
```

## 3. 用数字理解“三角形”

```csharp
mesh.vertices = new[]
{
    new Vector3(0, 0, 0),   // 顶点 0
    new Vector3(1, 0, 0),   // 顶点 1
    new Vector3(0, 1, 0),   // 顶点 2
};
mesh.triangles = new[] { 0, 2, 1 };   // 每 3 个数字 → 一个三角形
```

- 顶点是坐标；**三角形本身没有大小和坐标**，它只是 3 个顶点的编号；
- 三角形的形状完全由这 3 个顶点的坐标决定；
- 上面这个三角形：两边各 1 米，斜边 √2 → 直角三角形，面积 0.5 m²；
- 顶点是**共享**的：4 个顶点可以组成 2 个三角形 → 一个正方形。

```text
(0,1) ─────── (1,1)
  │  ╲       │        vertices = { (0,0,0),(1,0,0),(1,1,0),(0,1,0) }
  │    ╲     │        triangles = { 0,2,1,  0,3,2 }
  │      ╲   │
(0,0) ─────── (1,0)
```

- 一个立方体：8 个顶点（带重复时 24 个），12 个三角形；
- 一个角色：几千到几万个三角形；
- 顶点数据会被**插值**到三角形内部（UV、法线在三个顶点之间平滑过渡）。

**“在模型空间”**：顶点坐标相对于物体自身原点；`transform.position / rotation / scale` 改变的是整个模型，Mesh 里的顶点数据不变。

## 4. 组件与资产

| 名词 | 人话 |
|---|---|
| **Transform** | position / rotation / scale |
| **MeshFilter** | 组件，拿着一个 Mesh（“我有这个形状”） |
| **MeshRenderer** | 组件，拿 Mesh + Material 去画（“显示出来”） |
| **SkinnedMeshRenderer** | 带骨骼蒙皮的 Renderer（角色动画模型） |
| **Material（材质）** | 一份 Shader + 参数（颜色、贴图） |
| **Shader** | GPU 程序：怎么把顶点和像素算出来 |
| **Texture（贴图）** | 图片数据：颜色、法线、遮罩… |
| **Light** | 光：Directional 平行光 / Point 点光 / Spot 聚光 |
| **Camera** | 摄像机：视角、透视/正交 |

```text
MeshFilter（拿着 Mesh） → MeshRenderer（用 Material 画） → Shader（算颜色）
```

**只加 MeshFilter 不显示，只加 MeshRenderer 也不显示，两个都要。**

## 5. 渲染过程（常考词）

| 名词 | 人话 |
|---|---|
| **顶点着色器 Vertex Shader** | 每个顶点：位置从模型空间变到裁剪空间（还算法线/UV） |
| **光栅化 Rasterization** | 把三角形变成屏幕上的像素（片元）；顶点数据在内部插值 |
| **片元着色器 Fragment Shader** | 每个像素算颜色：采样贴图、算光照 |
| **深度测试 Depth Test** | 离相机远的像素被近的挡住，不画 |
| **混合 Blend** | 半透明：新颜色和旧颜色按 alpha 混合 |
| **剔除 Cull** | 背面朝相机的三角形不画（`Cull Back`） |
| **Overdraw** | 同一个像素被画多次（透明特效常见，浪费 GPU） |
| **Draw Call** | CPU 叫 GPU “画一次”的命令；次数少才快 |
| **批处理 Batching** | 把多个物体合并成一次 draw |
| **SRP Batcher** | URP 的批处理；要求 shader 变量包在 `UnityPerMaterial` CBUFFER |
| **后处理 Post Processing** | 画面画完后统一处理：Bloom、抗锯齿、色调映射… |

## 6. 光照与贴图

| 名词 | 人话 |
|---|---|
| **法线贴图 Normal Map** | 存“表面朝向”的贴图，让光照看着有凹凸；不改几何轮廓 |
| **切线空间 Tangent Space** | 法线贴图用的坐标系（切线、法线、副切线） |
| **Albedo / Base Color** | 基础颜色 |
| **Metallic** | 金属度（0 非金属，1 金属） |
| **Smoothness / Roughness** | 光滑度 / 粗糙度（决定高光） |
| **PBR** | 基于物理的渲染：用这些参数按物理公式算光照 |
| **Lightmap** | 烘焙好的光照贴图（静态光照，运行时不实时算） |
| **Gizmos** | Scene 视图的调试图形（`OnDrawGizmos` 里画线画框） |

## 7. 先背这 6 个

```text
Mesh = 顶点 + 三角形 + 法线 + UV
MeshFilter = 拿着 Mesh
MeshRenderer = 用 Material 画
Shader = 顶点着色 + 片元着色
UV = 贴图坐标
法线 = 表面朝向，光照用
```

## 8. 配套

- `Unity_Mesh与Renderer_学习笔记.md`（状态：没学过 / 待学）
- `Unity_Shader入门_学习笔记.md`（状态：未理解）
- `Unity_Shader与渲染管线面试总结.md`、`Unity渲染与性能优化面试总结.md`
