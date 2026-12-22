# Unity Shader 入门（学习笔记）

> **状态：未理解（2026-12-22 用户标记）**
> 概念和代码看了一遍，但还没有真正消化；下次回来按这篇文章的顺序重看。

## 1. Shader 是什么

跑在显卡上的小程序，决定“屏幕上每个像素最终是什么颜色”。

```text
Mesh     → 形状：顶点 + 三角形 + 法线 + UV
Texture  → 图片数据：颜色 / 法线 / 遮罩
Shader   → 计算规则：怎么根据顶点、贴图、光照算出颜色
Material → 一份 Shader + 一组参数（颜色、贴图、滑条）

Shader 是菜谱，Material 是按菜谱填好的一份配料表。
```

## 2. 渲染流程（最简版）

```text
① 顶点着色器 Vertex
   每个顶点：模型空间坐标 → 裁剪空间（还要处理方法线、UV）
② 光栅化 Rasterization
   三角形 → 片元（像素）；顶点之间的数据被插值
③ 片元着色器 Fragment
   每个像素：采样贴图、算光照、算出颜色
④ 深度测试 + 混合
   被挡住 → 丢掉；透明 → Blend
⑤ 写入帧缓冲 → 屏幕
```

**顶点管“形状和位置”，片元管“颜色”。**

## 3. 一个最小的 URP Shader（先看结构）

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
                return c;                                                   // 输出颜色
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
| `#include ...Core.hlsl` | 用 URP 工具函数（`TransformObjectToHClip` 等） |
| `CBUFFER_START(UnityPerMaterial)` | 材质级变量打包 → 兼容 SRP Batcher |
| `Attributes` / `Varyings` | 顶点输入 / 顶点到片元的传递数据 |
| `vert()` | 顶点着色器：位置变换、UV 处理 |
| `frag()` | 片元着色器：采样贴图、返回颜色 |
| `SV_POSITION` / `SV_Target` | 裁剪空间位置 / 输出颜色语义 |

## 4. 光照模型

| 模型 | 算什么 |
|---|---|
| Unlit | 不算光照，直接输出贴图颜色 |
| Lambert | 只有漫反射：`ndotl = saturate(dot(normalWS, lightDir))` |
| Blinn-Phong | 漫反射 + 高光：`halfDir = normalize(lightDir + viewDir)`，`pow(saturate(dot(n,halfDir)), shininess)` |
| PBR（Lit） | albedo + metallic + smoothness + normal，按微表面模型算 |

面试答：**PBR 用 metallic/smoothness 描述材质，光照更接近物理；Lambert 只有漫反射，Blinn-Phong 多了高光。**

## 5. 高频概念

| 概念 | 一句话 |
|---|---|
| 法线贴图 Normal Map | 存表面朝向，让光照有凹凸；不改几何轮廓 |
| UV | 贴图坐标；`TRANSFORM_TEX` 做平铺/偏移 |
| 切线空间 | 法线贴图所在空间；需要顶点切线 |
| 透明 / Blend | `Blend SrcAlpha OneMinusSrcAlpha`；透明不写深度、排序难 |
| Alpha Test / Clip | `clip(alpha - 0.5)`：阈值以下像素直接丢掉（硬边透明） |
| Cull | `Cull Back/Front/Off` 剔除背面 |
| RenderQueue | 控制谁先画谁后画 |
| Stencil | 模板缓冲：描边、遮罩、UI 裁剪 |
| Shader Graph | 节点连线生成 shader |
| 变体 Variants | 关键字组合膨胀，影响包体和编译时间 |

## 6. Unity 的三种 Shader 写法

```text
Built-in 管线：
  Surface Shader（#pragma surface surf Standard，自动生成光照代码）
  Vertex/Fragment（手写 vert/frag）

URP（本项目用的）：
  HLSL 手写 shader（上面的例子；URP 不支持 Surface Shader）
  Shader Graph（节点图，生成 HLSL）

Compute Shader：GPU 通用计算，不画画面
```

## 7. 性能要点

```text
1. 减少纹理采样
2. 少用动态分支；能 step/lerp 代替 if 就用
3. 移动端用 half 精度，减少 Overdraw（透明尤甚）
4. 关键字变体要克制（shader_feature / multi_compile），可剥离
5. 共享材质 → SRP Batcher / GPU Instancing 生效；MaterialPropertyBlock 会破坏 SRP Batcher
6. 用 Frame Debugger 看 draw call，用 Profiler/真机看 GPU
```

## 8. 常考面试题

1. Shader、Material、Texture、Mesh 各是什么？
2. 顶点着色器和片元着色器分别做什么？
3. 模型空间 → 世界 → 裁剪空间怎么变换？
4. 法线贴图为什么能显出凹凸但不加三角形？
5. 透明为什么会有排序问题？怎么缓解？
6. `renderer.material` vs `sharedMaterial` vs `MaterialPropertyBlock`？
7. Shader 变体为什么会膨胀？
8. 怎么优化一个 shader？
9. Built-in、URP、HDRP 的 shader 能通用吗？
10. SRP Batcher 是什么？

## 9. 还没理解 / 下次要看

- HLSL 语法（`float4`、`half4`、`SV_Position` 之类的语义）
- 顶点变换为什么是乘矩阵到裁剪空间、`TransformObjectToHClip` 里做了什么
- 光照公式里的 dot、normalize、pow 分别为什么这样写
- PBR 的 metallic/smoothness 怎么参与计算
- 透明混合、深度测试、Stencil 的实际用途
- 变体 / SRP Batcher / GPU Instancing 的关系

## 10. 配套资料

- 本文配套的已有专题：`Unity_Shader与渲染管线面试总结.md`、`Unity渲染与性能优化面试总结.md`
- 关键词：Unity ShaderLab、HLSL、URP Shader、Shader Graph、Catlike Coding
