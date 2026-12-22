# Unity 地形生成代码笔记（TerrainGenerator 逐段理解）

> **状态：概念基本理解（2026-12-22 用户确认）；代码细节（BuildHeights / BuildSplat / FBM / blend 推导等）仍需复习。**
>
> 配合 `D:\unity\rpgdemo\Assets\Editor\Tools\TerrainGenerator.cs` 阅读。
> 记录「生成一块地形」涉及的数据结构、数学函数和每个坑。名词定义另见《Unity 名词速查》。

## 1. 总流程

```text
Build()
├─ EnsureFolder(Root)                 建目录
├─ LoadPbrTexture × 4                 取 ambientCG 的 Color / Normal（没有就退回程序化噪声）
├─ MakeLayer × 2                      生成/更新 Grass.terrainlayer、Rock.terrainlayer
├─ TerrainData（有则加载，无则 new + CreateAsset）
│    ├─ heightmapResolution = 257
│    ├─ alphamapResolution  = 256
│    ├─ size = (256, 40, 256)
│    ├─ terrainLayers = { grass, rock }
│    ├─ SetHeights(BuildHeights)      ← 高度图（形状）
│    └─ SetAlphamaps(BuildSplat)      ← 混合图（草/岩权重）
├─ new GameObject + Terrain + TerrainCollider + 赋 data（位置 -128, 0, -128）
├─ Shader.Find("Universal Render Pipeline/Terrain/Lit") + Material → materialTemplate
├─ 没有灯就补一盏平行光
└─ AssetDatabase.SaveAssets()
```

**顺序约束**：先分辨率 → 再 `terrainLayers` → 再 `SetHeights` / `SetAlphamaps`。数组大小必须等于对应分辨率，混合图第三维必须等于图层数。

## 2. 高度图 `BuildHeights(res)` → `float[257, 257]`

每个值是 0~1 的相对高度：`1 × size.y(40 米) = 40 米`。

```csharp
float nx = x / (float)(res - 1);      // 0..256 → 0..1
float ny = y / (float)(res - 1);      // 归一化坐标（Terrain 的 API 都用 0~1）

float h = FBM(nx, ny, octaves: 4, freq: 3.2f, amp: 1f);   // 山坡候选高度
h = Mathf.Clamp01(h * 1.25f - 0.12f);                     // 拉对比、压低、夹回 0~1

float d = Vector2.Distance(new Vector2(nx, ny), center);  // center = (0.5, 0.5)
float blend = Mathf.SmoothStep(0f, 1f,
    Mathf.InverseLerp(SpawnFlatRadius * 0.6f, SpawnFlatRadius * 1.6f, d));

heights[y, x] = Mathf.Lerp(SpawnHeight, h, blend);        // 混合后写入
```

### 2.1 `FBM`（分形布朗运动）

```csharp
static float FBM(float x, float y, int octaves, float freq, float amp)
{
    float sum = 0f, norm = 0f;
    for (int i = 0; i < octaves; i++)
    {
        sum += Mathf.PerlinNoise(x * freq + i * 17.3f, y * freq + i * 9.7f) * amp;
        norm += amp;
        freq *= 2f;   // 下一层更密
        amp *= 0.5f;  // 下一层更弱
    }
    return sum / Mathf.Max(norm, 0.0001f);
}
```

- `Mathf.PerlinNoise(x, y)`：返回 0~1 的平滑噪声（同坐标永远同值）；
- 每层**频率 ×2、权重 ×0.5**，所以是「大起伏 + 中 + 小 + 细节」叠加；
- `+ i*17.3 / i*9.7`：每层错开坐标，避免图案重合；
- 最后除以 `norm`（权重和）→ 加权平均，结果仍在 0~1；`Max` 防除零。

| 层 i | 频率 | 权重 |
|---|---|---|
| 0 | 3.2 | 1.0 |
| 1 | 6.4 | 0.5 |
| 2 | 12.8 | 0.25 |
| 3 | 25.6 | 0.125 |

**对比度调整** `h * 1.25 - 0.12`：Perlin 叠完集中在 0.3~0.7，太“平”。
乘 1.25 拉开高低差，减 0.12 整体压低（低处更接近 0）；不动点是 0.48。
随后 `Clamp01` 把越界值夹回 0~1。

### 2.2 出生点压平：`blend`

| 量 | 含义 |
|---|---|
| `d` | 当前格子到中心 (0.5,0.5) 的直线距离（0~0.707；×256 就是米） |
| 内圈 | `SpawnFlatRadius * 0.6` = 0.10×0.6 = **0.06**（≈15 米） |
| 外圈 | `SpawnFlatRadius * 1.6` = 0.10×1.6 = **0.16**（≈41 米） |
| `InverseLerp(a,b,v)` | `(v−a)/(b−a)`，再自动夹到 0~1 |
| `SmoothStep(0,1,t)` | `3t² − 2t³`，把直线变 S 曲线（两端变化慢） |
| `blend` | 0 = 全平地；1 = 全山坡；中间 = 按比例 |

```text
d ≤ 0.06        → blend = 0    → 结果恒等于 SpawnHeight (0.18 → 7.2 米)
0.06 < d < 0.16 → blend 0~1    → 0.18 与 h 之间混合
d ≥ 0.16        → blend = 1    → 结果恒等于 h
```

**`Mathf.Lerp(a, b, t) = a + (b − a) × t`**：按百分比在两个值之间取。
`Lerp(0.18, h, blend)`：`blend` 是百分比，不是高度；`Lerp` 不会自动夹 `t`（这里已被 SmoothStep 保证在 0~1）。

### 2.3 三个实际格子的算例（res=257，center=(128,128)）

| 例 | 格子 (x,y) | nx | d | t=(d−0.06)/0.10 | blend | 假设 h | 最终 | 米 |
|---|---|---|---|---|---|---|---|---|
| 内圈 | (136,128) | 0.53125 | 0.03125 | −0.2875 → 夹 0 | 0 | 0.35（不用） | 0.18 | 7.2 |
| 过渡带 | (156,128) | 0.609375 | 0.109375 | 0.49375 | 0.4906 | 0.44 | 0.308 | 12.3 |
| 外圈 | (192,128) | 0.75 | 0.25 | 1.9 → 夹 1 | 1 | 0.62 | 0.62 | 24.8 |

过渡带手算：`t = 0.49375`，`blend = 3t² − 2t³ = 0.4906`，`0.18 + (0.44−0.18)×0.4906 = 0.3076`。

### 2.4 等价的 if 写法（帮助理解）

```csharp
if (d <= 0.06f) height = SpawnHeight;
else if (d >= 0.16f) height = h;
else
{
    float t = (d - 0.06f) / 0.10f;
    float s = 3*t*t - 2*t*t*t;
    height = SpawnHeight + (h - SpawnHeight) * s;
}
```

## 3. 混合图 `BuildSplat(data)` → `float[256, 256, 2]`

```csharp
int res = data.alphamapResolution;
var map = new float[res, res, 2];

float nx = (x + 0.5f) / res;   // 取像素中心
float ny = (y + 0.5f) / res;

float slope = data.GetSteepness(nx, ny);   // 该点坡度，0~90 度
float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(15f, 38f, slope));

float noise = Mathf.PerlinNoise(nx * 24f, ny * 24f);
rock = Mathf.Clamp01(rock * 0.8f + noise * 0.2f);

map[y, x, 0] = 1f - rock;   // 草
map[y, x, 1] = rock;        // 岩石
```

| 量 | 说明 |
|---|---|
| `map[y,x,0]` / `[y,x,1]` | 第 0 层（草）/ 第 1 层（岩石）的权重，**相加必须 = 1** |
| `GetSteepness(nx,ny)` | TerrainData 的方法，返回坡度角 0~90° |
| `InverseLerp(15,38,slope)` | 15° 以下 → 0；38° 以上 → 1；中间线性 |
| `SmoothStep` | 让过渡呈 S 形 |
| `PerlinNoise(nx*24, ny*24)` | 0~1 的噪声；`×24` 决定斑块大小（整个地形约 24 个周期） |
| `rock*0.8 + noise*0.2` | 80% 坡度 + 20% 噪声，把等高线硬边界打“毛” |

坡度 → rock 权重（噪声前）：

| 坡度 | t=(s−15)/23 | rock |
|---|---|---|
| ≤15° | 0 | 0 |
| 20° | 0.217 | 0.12 |
| 25° | 0.435 | 0.40 |
| 30° | 0.652 | 0.72 |
| ≥38° | 1 | 1 |

**第三维下标 = `terrainLayers` 的下标**：`terrainLayers[0]=grass` 对应 `map[...,0]`，写反草岩互换。

## 4. 图层、贴图、材质

### 4.1 `TerrainLayer` 关键属性

```csharp
layer.diffuseTexture   = tex;       // 颜色贴图（Grass004/Color.jpg 或 Rock030/Color.jpg）
layer.normalMapTexture = normal;    // 法线贴图；null = 这层没有凹凸
layer.tileSize         = new Vector2(tile, tile);  // 每多少米重复一次（世界单位，不是 UV）
layer.metallic         = 0f;
layer.smoothness       = smoothness; // 0 哑光，1 像镜子（草地 0.12，岩石 0.18）
layer.normalScale      = 1f;        // 法线强度（默认 1，可选）
```

草地 tile = 10 米、岩石 tile = 22 米 → 256 米地块上分别重复约 25.6 / 11.6 次。
`tileSize` 越大，贴图在地面上显得越大（被放大），但像素数不变 → 更糊。

### 4.2 UV 与平铺

- UV 是「在贴图上取哪个位置」的坐标，0~1 是整张图，左下角 (0,0)；
- Terrain 没有手写 UV：**`uv = 世界坐标 ÷ tileSize`**；
- UV 超过 1 要靠 `wrapMode = Repeat` 绕回，否则边缘会被拉成色带；
- 「从哪开始用」是 `offset`，不是 UV。

### 4.3 法线贴图（Normal map）

- 存的是每个像素的**表面朝向向量**（RGB 编码 xyz），不是颜色；
- 作用：不增加三角形，让光照画出凹凸（草皮起伏、石头颗粒）；
- 导入要求：`textureType = NormalMap`、`sRGBTexture = false`、`wrapMode = Repeat`；
- ambientCG 用 `NormalGL`（OpenGL 约定，绿色朝上），与 Unity 一致；别用 `NormalDX`。

### 4.4 材质 `Terrain_Test_Mat.mat`

```csharp
var shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
mat = new Material(shader) / 复用已有 .mat;
AssetDatabase.CreateAsset(mat, MatPath);
terrain.materialTemplate = mat;
```

- URP 下不给地形指定 Terrain/Lit 材质 → **粉色**；
- 材质里**不存贴图**：颜色/法线来自 TerrainLayer，权重来自混合图；
- `Shader.Find` 返回 null 时只警告、不创建材质（内置管线项目不需要这一步）。

### 4.5 `LoadPbrTexture(pack, file)`

```csharp
string path = $"{PbrRoot}/{pack}/{file}";     // Assets/Art/Environment/Textures/Grass004/Color.jpg
var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
if (tex == null) return null;                  // 调用方回退程序化噪声

if (file.Contains("Normal"))                   // 只有法线图才纠正导入设置
{
    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
    if (importer != null && importer.textureType != TextureImporterType.NormalMap)
    {
        importer.textureType = TextureImporterType.NormalMap;
        importer.sRGBTexture = false;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.SaveAndReimport();             // 改导入设置必须重导才生效
    }
}
return AssetDatabase.LoadAssetAtPath<Texture2D>(path);   // 重导后重新加载，避免旧引用失效
```

它主要做的是**加载**；“导入”只在法线类型不对、触发 `SaveAndReimport` 时发生。

## 5. 数值函数速查

| 函数 | 公式 | 作用 |
|---|---|---|
| `Mathf.Clamp01(v)` | 夹到 0~1 | 越界截断 |
| `Mathf.Lerp(a,b,t)` | `a + (b−a)·t` | 按比例取值（不夹 t） |
| `Mathf.InverseLerp(a,b,v)` | `(v−a)/(b−a)`，夹 0~1 | 区间映射成百分比 |
| `Mathf.SmoothStep(0,1,t)` | `3t² − 2t³` | 平滑过渡 |
| `Mathf.PerlinNoise(x,y)` | — | 0~1 平滑噪声 |
| `Vector2.Distance(a,b)` | `√(dx²+dy²)` | 两点距离 |
| `TerrainData.GetSteepness(nx,ny)` | — | 坡度角（度） |
| `TerrainData.SampleHeight(worldPos)` | — | 该点地面高度（相对地形原点） |
| `TerrainData.SetHeights(0,0,arr)` | — | 写高度，arr 大小 = heightmapResolution |
| `TerrainData.SetAlphamaps(0,0,arr)` | — | 写权重，arr = [res,res,层数] |

## 6. 可调参数一览（都在 TerrainGenerator.cs 顶部或 BuildHeights / BuildSplat）

| 参数 | 现值 | 作用 |
|---|---|---|
| `TerrainSize` | 256 | 地块边长（米） |
| `TerrainHeight` | 40 | 最高高度（米） |
| `HeightRes` | 257 | 高度图分辨率（2ⁿ+1） |
| `AlphaRes` | 256 | 混合图分辨率（2 的幂） |
| `SpawnFlatRadius` | 0.10 | 内圈 = ×0.6 ≈ 15 米，外圈 = ×1.6 ≈ 41 米 |
| `SpawnHeight` | 0.18 | 平地高度 = 0.18×40 = 7.2 米 |
| 对比度 | ×1.25 − 0.12 | 拉高低差并压低 |
| FBM | 4 层 / 3.2 / 1 | 山的大小与细节 |
| 草 tile | 10 米 | 越小越密 |
| 岩 tile | 22 米 | 越大越稀 |
| 草/岩 smoothness | 0.12 / 0.18 | 反光强弱 |
| 岩石阈值 | 15° / 38° | 坡度到多少开始/全部变成岩石 |
| 噪声权重 | ×24 / 0.8+0.2 | 斑块大小 / 打散强度 |

## 7. 想加第 3 层（沙地）

```csharp
data.terrainLayers = new[] { grass, rock, sand };      // ① 数组 3 个
var map = new float[res, res, 3];                      // ② 第三维改 3
map[y, x, 0] = 1f - rock - sand;                       // ③ 草 = 剩下的
map[y, x, 1] = rock;
map[y, x, 2] = sand;
```

- 每像素权重相加必须 = 1；
- 层数有上限（常见 8 层），且每多一层 shader 采样更多、内存更多 → 一般 3~4 层够用；
- 4 层以上会多占一张控制贴图。

## 8. 常见错误

| 现象 | 原因 |
|---|---|
| 地形粉色 | URP 下没指定 Terrain/Lit 材质 |
| 地面空白 | Terrain / Collider 没赋 `terrainData` |
| 角色穿地 | 只挂了 Terrain 没挂 TerrainCollider |
| 草岩互换 | `terrainLayers` 顺序与混合图通道不一致 |
| 地形局部发黑 | 混合图权重相加 ≠ 1 |
| SetHeights 报错 | 数组大小 ≠ heightmapResolution |
| 法线凹凸不对劲 | 没设 NormalMap 类型 / 用了 NormalDX / 开着 sRGB |
| 贴图被拉边 | `wrapMode` 不是 Repeat |
| 重复运行两个地形 | 没删旧的 `Terrain_Test`（`GameObject.Find` + `DestroyImmediate`） |
| 改了导入设置没效果 | 没 `SaveAndReimport` |
| 出生点在坡上 | 没做 blend 压平，或 SpawnFlatRadius 太小 |

## 9. 相关文件

| 文件 | 说明 |
|---|---|
| `Assets/Editor/Tools/TerrainGenerator.cs` | 地形生成（本笔记对应代码） |
| `Assets/Editor/Tools/EnvironmentArtBuilder.cs` | 材质、树/石/灌木 Prefab、散布植被 |
| `Assets/Art/Environment/Textures/Grass004`、`Rock030` | ambientCG PBR 贴图（CC0） |
| `Assets/Art/Environment/Terrain/` | 运行菜单后生成的资产：Terrain_Test.asset、Grass/Rock.terrainlayer、Terrain_Test_Mat.mat 等 |
