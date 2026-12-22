# Unity Mesh 与 Renderer（学习笔记）

> **状态：没学过 / 待学（2026-12-22 整理，用户说之后会看）**
> 一句话：`Mesh` 存形状数据，`MeshFilter` 拿着 Mesh，`MeshRenderer` 用 Material 把它画出来。

## 1. 一张表分清

| 名字 | 是什么 | 负责 |
|---|---|---|
| **Mesh** | 数据资产：顶点、三角形、法线、UV、切线… | “形状长什么样” |
| **MeshFilter** | 组件：持有一个 Mesh 的引用 | 把 Mesh 交给 Renderer |
| **MeshRenderer** | 组件：用材质把 Mesh 画出来 | 真正上屏 |
| **SkinnedMeshRenderer** | 带骨骼蒙皮的 Renderer | 角色、动画模型 |
| **Material** | 资产：Shader + 一组参数 | 怎么画（颜色/贴图/光照） |
| **Shader** | GPU 程序 | 计算规则 |
| **Texture** | 图片数据 | 贴图 |

```text
MeshFilter（拿着 Mesh） → MeshRenderer（用 Material 画） → Shader（算颜色）
                                ↑
                            Material（Shader + 参数）
```

## 2. Mesh 里有什么

```text
vertices     Vector3[]   顶点位置（模型空间）
triangles    int[]       三角形顶点索引（每 3 个一个三角形）
normals      Vector3[]   法线（光照用）
uv           Vector2[]   贴图坐标
tangents     Vector4[]   切线（法线贴图用）
colors       Color[]     顶点色
bones / bindposes        蒙皮数据（SkinnedMeshRenderer 用）
subMeshCount             子网格数量
```

**submesh（子网格）**：一个 Mesh 可以拆成多个子网格，每个子网格对应一个材质 → `MeshRenderer.sharedMaterials` 是数组。

## 3. 代码造一个三角形

```csharp
var mesh = new Mesh();
mesh.vertices = new[]
{
    new Vector3(0, 0, 0),
    new Vector3(1, 0, 0),
    new Vector3(0, 1, 0),
};
mesh.triangles = new[] { 0, 2, 1 };   // 3 个索引 = 1 个三角形

mesh.RecalculateNormals();            // 自动算法线
mesh.RecalculateBounds();             // 自动算包围盒

var go = new GameObject("Triangle");
go.AddComponent<MeshFilter>().sharedMesh = mesh;
var mr = go.AddComponent<MeshRenderer>();
mr.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
```

要点：

- 只加 MeshFilter 不显示（没有 Renderer 画）；
- 只加 MeshRenderer 不显示（没有 Mesh 可画）；
- 两个都要。

## 4. 最容易踩的坑

```csharp
meshFilter.mesh        // 首次访问会 Clone 一份 Mesh（副本）
meshFilter.sharedMesh  // 直接用资产本身
renderer.material      // 首次访问会实例化一份材质副本
renderer.sharedMaterial// 共享材质（影响所有用它的物体）
```

- 只读时优先 `sharedMesh` / `sharedMaterial`（省实例化）；
- 要改“这一个物体自己的参数”才用 `mesh` / `material`；
- 改共享材质会影响所有引用它的物体。

## 5. 和 Shader 的关系

```text
MeshFilter 给出 vertices / triangles / normals / uv
        ↓
顶点着色器：把顶点从模型空间变到屏幕
        ↓
光栅化：三角形变像素，数据被插值
        ↓
片元着色器：用 UV 采样 Material 里的贴图、按光照算颜色
        ↓
屏幕
```

**Shader 读的是 Mesh 的顶点数据 + Material 的参数。**

## 6. 模型文件进来以后

把 `.fbx` / `.gltf` 拖进 Unity，得到的资产里：

```text
模型资产
├─ Mesh（可能多个：身体、武器…）
├─ Material（或需要自己给）
└─ 预制体（拖进场景带有 MeshFilter + MeshRenderer + SkinnedMeshRenderer）
```

“模型在场景里显示” = 一组 MeshFilter / MeshRenderer 组件，不是“一个文件直接画”。

## 7. 视频推荐

- [B站：Re技美（1-2）渲染管线基础](https://www.bilibili.com/video/BV1FpvkB3Eee/)（约 33 分钟，系统讲渲染管线）
- [Unity Learn：Explore meshes and rendering](https://learn.unity.com/course/usc-unity-virtual-production/unit/creative-core-shaders-and-materials/tutorial/explore-meshes-and-rendering)（官方，讲 Mesh Filter / Mesh Renderer 组件）
- [B站：Unity6 Shader 零基础小白入门教程](https://www.snm0516.aisee.tv/zh-Hans/video/BV1FKKtzyESL/)（渲染管线、顶点/片元着色器、材质）
- [Catlike Coding · Rendering](https://catlikecoding.com/unity/tutorials/)（英文经典手写 shader 系列）

## 8. 配套

- `Unity_Shader入门_学习笔记.md`（状态：未理解）
- `Unity_灯光与粒子系统_学习笔记.md`（状态：没学过）
- `Unity_Shader与渲染管线面试总结.md`
