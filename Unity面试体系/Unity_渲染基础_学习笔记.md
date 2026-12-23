# Unity 渲染基础（Mesh / Shader / 渲染管线）学习笔记

> **状态：浅学（2026-12-23 合并整理）**——名词和整体图景认识一遍，不深入原理；Shader 部分仍偏「未理解」。
> 2026-12-23 把原来重复的三篇（`Unity_Shader入门_学习笔记.md`、`Unity_Mesh与Renderer_学习笔记.md`、`Unity_渲染管线与Mesh概念_学习笔记.md`）合并成本文，旧文件已删除。
> 正式面试专题：`Unity_Shader与渲染管线面试总结.md`、`Unity渲染与性能优化面试总结.md`

---

## 1. 先记这张表：五个东西的分工

| 名字 | 是什么 | 负责 |
|---|---|---|
| **Mesh** | 数据资产：顶点、三角形、法线、UV、切线… | “形状长什么样” |
| **Material（材质）** | 一份 Shader + 参数（颜色、贴图） | “怎么画” |
| **Shader** | GPU 程序 | 计算规则：顶点怎么变、像素怎么算 |
| **Texture（贴图）** | 图片数据：颜色、法线、遮罩… | 被采样 |
| **Renderer** | 组件：用 Material 把 Mesh 画出来 | 真正上屏 |

```text
MeshFilter（拿着 Mesh） → MeshRenderer（用 Material 画） → Shader（算颜色）
```

Shader 是菜谱，Material 是按菜谱填好的一份配料表。

---

## 2. Unity 的渲染管线一览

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

**SRP 是可编程的渲染管线**：渲染流程写在 C# + Shader 里，可以改（写自己的 RenderPipelineAsset、Renderer、RenderPass）。Built-in 的流程写死在引擎里。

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

### 管线相关概念

| 概念 | 一句话 |
|---|---|
| Forward / Deferred | 光照逐物体算 / 先存 G-Buffer 再统一算 |
| Renderer Feature | URP 的扩展点（自己加 Pass：描边、水、后处理） |
| SRP Batcher | SRP 的批处理；要求材质变量放在 `UnityPerMaterial` 的 CBUFFER 里 |
| Volume | URP/HDRP 的后处理容器（Bloom、Tonemapping、Depth of Field…） |
| Shader Graph | 节点图生成 shader |
| 管线切换 | 不兼容：材质 shader 要换、自定义 shader 要重写、后处理要重配 |

---

## 3. Mesh 概念（必须知道）

| 名词 | 人话 |
|---|---|
| **顶点 Vertex** | 空间里的一个点 `(x, y, z)`，单位米，在模型空间（以物体自身原点为参照） |
| **三角形 Triangle** | 由 3 个顶点组成；GPU 只会画三角形，所以“形状” = 一堆三角形 |
| **索引 Index** | `triangles` 数组里存的顶点编号（每 3 个 = 一个三角形） |
| **法线 Normal** | 顶点“朝外”的单位向量；光照算 `dot(法线, 光方向)` 决定亮暗 |
| **切线 Tangent** | 表面上的“横向”方向，和法线一起定义切线空间（法线贴图用） |
| **UV** | 贴图坐标（0~1）：模型上的点去贴图哪个位置取颜色 |
| **顶点色** | 每个顶点带的颜色，shader 可用 |
| **子网格 submesh** | Mesh 里的三角形分组，每组一个材质 → `sharedMaterials` 是数组 |
| **包围盒 Bounds** | 包住 Mesh 的盒子，剔除/检测用 |

顶点上还带：`position / normal / uv / tangent / color`。

### 用数字理解“三角形”

```csharp
mesh.vertices = new[]
{
    new Vector3(0, 0, 0),   // 顶点 0
    new Vector3(1, 0, 0),   // 顶点 1
    new Vector3(0, 1, 0),   // 顶点 2
};
mesh.triangles = new[] { 0, 2, 1 };   // 每 3 个数字 → 一个三角形
```

- 顶点是坐标；**三角形本身没有大小和坐标**，只是 3 个顶点的编号；
- 三角形的形状完全由 3 个顶点坐标决定；
- 上面这个三角形：两边各 1 米、斜边 √2 → 面积 0.5 m²；
- 顶点**共享**：4 个顶点可组成 2 个三角形 → 一个正方形。

```text
(0,1) ─────── (1,1)
  │  ╲       │        vertices = { (0,0,0),(1,0,0),(1,1,0),(0,1,0) }
  │    ╲     │        triangles = { 0,2,1,  0,3,2 }
  │      ╲   │
(0,0) ─────── (1,0)
```

- 立方体：8 个顶点（带重复 24 个），12 个三角形；角色：几千到几万；
- 顶点数据会被**插值**到三角形内部（UV、法线在三个顶点之间平滑过渡）；
- **在模型空间**：顶点坐标相对物体自身原点；`transform.position / rotation / scale` 改变整个模型，Mesh 数据不变。

### Mesh 最容易踩的坑

```csharp
meshFilter.mesh        // 首次访问会 Clone 一份 Mesh（副本）
meshFilter.sharedMesh  // 直接用资产本身
renderer.material      // 首次访问会实例化一份材质副本
renderer.sharedMaterial// 共享材质（影响所有用它的物体）
```

- 只读时优先 `sharedMesh` / `sharedMaterial`；
- 只加 MeshFilter 不显示，只加 MeshRenderer 也不显示，**两个都要**。

### 模型文件进来以后

```text
模型资产（.fbx/.gltf）
├─ Mesh（可能多个：身体、武器…）
├─ Material（或需要自己给）
└─ 预制体（拖进场景带 MeshFilter + MeshRenderer / SkinnedMeshRenderer）
```

---

## 4. 组件与资产

| 名词 | 人话 |
|---|---|
| **Transform** | position / rotation / scale |
| **MeshFilter** | 组件，拿着一个 Mesh |
| **MeshRenderer** | 组件，拿 Mesh + Material 去画 |
| **SkinnedMeshRenderer** | 带骨骼蒙皮的 Renderer（角色动画模型） |
| **Material（材质）** | 一份 Shader + 参数 |
| **Shader** | GPU 程序：怎么把顶点和像素算出来 |
| **Texture（贴图）** | 图片数据 |
| **Light** | 光：Directional 平行光 / Point 点光 / Spot 聚光 |
| **Camera** | 摄像机：视角、透视/正交 |

---

## 5. Shader：一个最小 URP Shader

```hlsl
Shader "Custom/SimpleUnlit"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
            CBUFFER_END

            Texture2D _BaseMap;
            SamplerState sampler_BaseMap;

            struct Attributes                 // 顶点输入
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings                   // 顶点 → 片元 传递
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);  // 模型→裁剪空间
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);                    // 平铺/偏移
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                return c;
            }
            ENDHLSL
        }
    }
}
```

| 块 | 作用 |
|---|---|
| `Shader "Custom/SimpleUnlit"` | Shader 名字（材质下拉里找） |
| `Properties` | 暴露给 Inspector 的参数，对应 Material 里的值 |
| `SubShader` | 一种渲染方案；可写多个（不同平台降级） |
| `Pass` | 一次绘制；一个 SubShader 可有多个 Pass |
| `Tags { "RenderPipeline"="UniversalPipeline" }` | 声明 URP shader，管线不匹配会跳过 |
| `Tags { "LightMode"="UniversalForward" }` | 这个 Pass 何时被调用 |
| `#pragma vertex vert` / `fragment frag` | 指定顶点/片元函数 |
| `#include ...Core.hlsl` | 用 URP 工具函数 |
| `CBUFFER_START(UnityPerMaterial)` | 材质级变量打包 → 兼容 SRP Batcher |
| `Attributes` / `Varyings` | 顶点输入 / 顶点到片元的传递数据 |
| `vert()` | 顶点着色器：位置变换、UV 处理 |
| `frag()` | 片元着色器：采样贴图、返回颜色 |
| `SV_POSITION` / `SV_Target` | 裁剪空间位置 / 输出颜色语义 |

### 光照模型

| 模型 | 算什么 |
|---|---|
| Unlit | 不算光照，直接输出贴图颜色 |
| Lambert | 只有漫反射：`ndotl = saturate(dot(normalWS, lightDir))` |
| Blinn-Phong | 漫反射 + 高光：`halfDir = normalize(lightDir + viewDir)`，`pow(saturate(dot(n,halfDir)), shininess)` |
| PBR（Lit） | albedo + metallic + smoothness + normal，按微表面模型算 |

### Unity 的三种 Shader 写法

```text
Built-in：Surface Shader（#pragma surface，自动生成光照） / 手写 vert/frag（CG）
URP：     HLSL 手写（上面的例子；URP 不支持 Surface Shader） / Shader Graph
通用：    Compute Shader（GPU 通用计算，不画画面）
```

---

## 6. 渲染过程（常考词）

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
| **Alpha Test / Clip** | `clip(alpha - 0.5)` 阈值以下像素直接丢掉（硬边透明） |
| **Stencil** | 模板缓冲：描边、遮罩、UI 裁剪 |
| **RenderQueue** | 控制谁先画谁后画 |

---

## 7. 光照与贴图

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

**透明**：`Blend SrcAlpha OneMinusSrcAlpha`；透明不写深度、排序难，容易 Overdraw。

---

## 8. 性能要点

```text
1. 减少纹理采样
2. 少用动态分支；能 step/lerp 代替 if 就用
3. 移动端用 half 精度，减少 Overdraw（透明尤甚）
4. 关键字变体要克制（shader_feature / multi_compile），可剥离
5. 共享材质 → SRP Batcher / GPU Instancing 生效；MaterialPropertyBlock 会破坏 SRP Batcher
6. 用 Frame Debugger 看 draw call，用 Profiler/真机看 GPU
```

---

## 9. 常考面试题

**管线**
1. Built-in 和 URP 的区别？→ URP 基于 SRP，性能好、可扩展，跨平台；Built-in 老、写死、教程多。
2. URP 和 HDRP 的区别？→ URP 面向性能/移动端，HDRP 面向高画质/PC 主机。
3. 什么是 SRP？→ 可编程渲染管线框架，URP/HDRP 都基于它。
4. 怎么切换管线？→ Graphics 里改 Render Pipeline Asset（外加材质升级）。
5. 什么是 Renderer Feature？

**Mesh / Shader**
6. Shader、Material、Texture、Mesh 各是什么？
7. 顶点着色器和片元着色器分别做什么？
8. 模型空间 → 世界 → 裁剪空间怎么变换？
9. 法线贴图为什么能显出凹凸但不加三角形？
10. 透明为什么会有排序问题？怎么缓解？
11. `renderer.material` vs `sharedMaterial` vs `MaterialPropertyBlock`？
12. Shader 变体为什么会膨胀？
13. 怎么优化一个 shader？
14. Built-in、URP、HDRP 的 shader 能通用吗？
15. SRP Batcher 是什么？

---

## 10. 先背这 6 个

```text
Mesh = 顶点 + 三角形 + 法线 + UV
MeshFilter = 拿着 Mesh
MeshRenderer = 用 Material 画
Shader = 顶点着色 + 片元着色
UV = 贴图坐标
法线 = 表面朝向，光照用
```

## 11. 还没理解 / 下次要看

- HLSL 语法（`float4`、`half4`、`SV_Position` 之类的语义）
- 顶点变换为什么是乘矩阵到裁剪空间、`TransformObjectToHClip` 里做了什么
- 光照公式里的 dot、normalize、pow 为什么这样写
- PBR 的 metallic/smoothness 怎么参与计算
- 透明混合、深度测试、Stencil 的实际用途
- 变体 / SRP Batcher / GPU Instancing 的关系
- URP 的 Renderer Feature 怎么写

## 12. 视频 / 资料

- [B站：Re技美（1-2）渲染管线基础](https://www.bilibili.com/video/BV1FpvkB3Eee/)（约 33 分钟）
- [Unity Learn：Explore meshes and rendering](https://learn.unity.com/course/usc-unity-virtual-production/unit/creative-core-shaders-and-materials/tutorial/explore-meshes-and-rendering)（官方，Mesh Filter / Mesh Renderer）
- [B站：Unity6 Shader 零基础小白入门教程](https://www.snm0516.aisee.tv/zh-Hans/video/BV1FKKtzyESL/)（渲染管线、顶点/片元着色器、材质）
- [Catlike Coding · Rendering](https://catlikecoding.com/unity/tutorials/)（英文经典手写 shader 系列）
- 配套专题：`Unity_Shader与渲染管线面试总结.md`、`Unity渲染与性能优化面试总结.md`
