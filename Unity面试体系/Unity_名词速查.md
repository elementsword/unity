# Unity 名词速查（地形 / 资产 / 编辑器）

> 用途：读代码或看教程时，遇到不认识的词先查这里。
> 每个词只给“一句话定义 + 在本项目哪里出现 + 最容易踩的坑”，不展开原理（原理见对应专题文档）。

## 1. 地形相关

| 名词 | 一句话 | 本项目里 | 常见坑 |
|---|---|---|---|
| **Terrain** | 地形**组件**，负责把地面画出来 | `Terrain_Test` 物体上的组件 | 只有组件没数据 → 空白 |
| **TerrainData** | 地形**数据资产**（`.asset`），存高度、混合图、图层列表 | `Terrain_Test.asset` | 它是资产不是组件，Hierarchy 里找不到 |
| **TerrainLayer** | 一层地表（`.terrainlayer`）：贴图 + 平铺 + 法线 | `Grass.terrainlayer` / `Rock.terrainlayer` | 不是贴图本身，删了它地面就没材质 |
| **TerrainCollider** | 地形**碰撞体**组件 | 同物体上 | 只挂 Terrain 不挂它 → 角色穿地 |
| **Heightmap（高度图）** | 一张二维数组，每个格子存 0~1 的高度 | `BuildHeights()` 生成 | 值 1 = `size.y`，不是 1 米 |
| **Alphamap / Splatmap（混合图）** | 每个格子存“各层地表占多少权重” | `BuildSplat()` 生成 | 权重相加必须 = 1 |
| **高度图分辨率** | 每边多少采样点 | `HeightRes = 257` | 必须 `2ⁿ+1` |
| **混合图分辨率** | 混合图每边多少像素 | `AlphaRes = 256` | 必须 2 的幂 |
| **size** | 地形世界尺寸（长、高、宽，米） | `(256, 40, 256)` | 改它不会自动改数组分辨率 |
| **`SampleHeight`** | 查某个世界坐标处地面多高 | “贴到地面”用 | 返回**相对地形原点**的高度 |
| **`GetSteepness`** | 查某点坡度（0~90 度） | 草/岩分布用 | 参数是 0~1 归一化坐标 |
| **细节层 / 树** | Paint Details / Paint Trees 刷的草和树 | 未使用 | 数量大时很吃性能 |

## 2. 资产与导入

| 名词 | 一句话 | 本项目里 | 常见坑 |
|---|---|---|---|
| **Asset（资产）** | 存在 `Assets/` 下、有 `.meta` 的文件 | 整个工程 | 磁盘上直接拖文件进来 Unity 不认 |
| **GUID** | 资产的唯一 ID，存在 `.meta` 里 | 引用靠它 | 只拷文件不拷 `.meta` → 引用断 |
| **`.meta`** | 每个资产旁边的配置文件，存 GUID 和导入设置 | 到处都有 | 删了它等于换 ID |
| **Importer（导入器）** | 决定资源怎么被导入（压缩、缩放、类型） | `TextureImporter` | 改了设置必须 `SaveAndReimport` |
| **Texture（贴图）** | 图片数据 | `Grass004/Color.jpg` | 颜色图要 sRGB，法线/粗糙度不要 |
| **Sprite** | 2D 精灵，UI 和 2D 用 | 头像、物品图标 | 和普通 Texture 是两种导入类型 |
| **PPU（Pixels Per Unit）** | 多少像素算 1 个 Unity 单位 | Sprite 导入设置 | 全项目要统一 |
| **mipmap** | 一张图的多级缩小副本，远处采样用 | 地形贴图开，UI 关 | 开着眼 UI 会糊、多占 33% 内存 |
| **Normal map（法线贴图）** | 存“表面朝向”的图，骗出凹凸光照 | `Normal.jpg` | 导入类型要选 NormalMap，GL/DX 别搞反 |
| **Material（材质）** | Shader + 一组参数，`.mat` 文件 | `Terrain_Test_Mat.mat` | 地形材质的贴图在图层里，不在材质里 |
| **Shader（着色器）** | 渲染代码，决定光照怎么算 | `Universal Render Pipeline/Terrain/Lit` | 管线和 shader 不匹配 → 粉色 |
| **ScriptableObject** | 可序列化的数据资产基类 | `ItemScriptableObject`、`CharacterDefinition` | 不是组件，不能挂物体 |
| **Prefab** | 可复用的物体模板 | 环境美术生成的树/石 | 改实例会产生 Override |
| **Override** | Prefab 实例相对源的差异 | 改实例字段时出现蓝线 | 属性改动用 `RecordPrefabInstancePropertyModifications` 登记 |

## 3. 编辑器扩展

| 名词 | 一句话 | 本项目里 | 常见坑 |
|---|---|---|---|
| **MenuItem** | 把静态方法注册成菜单项 | `Tools > RPGDemo > ...` | 必须是 `static` |
| **EditorWindow** | 自己开一个工具窗口 | 示例 `SimpleToolWindow` | `OnGUI` 一帧调用多次 |
| **CustomEditor** | 替换某个组件的 Inspector | `SpawnPointEditor` | 多选要加 `[CanEditMultipleObjects]` |
| **CustomPropertyDrawer** | 替换某个字段的绘制 | `MinMaxDrawer` | 要判类型 + 重写高度 |
| **PropertyAttribute** | 字段上的标签，携带参数 | `[MinMax(0,100)]` | 没有 Drawer 时它不起作用 |
| **AssetPostprocessor** | 资源导入时的钩子 | `TextureImportRule` | Post 阶段改设置要重导 |
| **SerializedObject** | 对象序列化数据的“编辑副本” | `serializedObject.Update()` | 不 Apply 改动丢失 |
| **SerializedProperty** | 副本里的一个字段节点 | `FindProperty("size")` | 找不到返回 null |
| **Undo 记录** | 一次可撤销的操作 | `Undo.RecordObject` | 改之前记录，改之后 SetDirty |
| **Undo 组** | 撤销的最小单位（一组记录） | `IncrementCurrentGroup` | 组内多条记录一次撤销 |
| **SetDirty** | 标记对象需要保存 | `EditorUtility.SetDirty` | 不调用可能不落盘 |
| **AssetDatabase** | 编辑器里操作资产的入口 | `FindAssets` / `CreateAsset` | 运行时不存在 |
| **batchmode** | 无界面命令行跑 Unity | CI 构建 | 会抢工程锁 |

## 4. 渲染管线

| 名词 | 一句话 | 备注 |
|---|---|---|
| **Built-in（内置管线）** | Unity 老默认管线 | 地形材质自动配好 |
| **URP** | 通用渲染管线（项目模板） | 地形要显式指定 Terrain/Lit 材质 |
| **粉色 / Missing Shader** | 材质引用的 shader 不存在 | URP 下地形最常见 |
| **materialTemplate** | Terrain 组件上用哪个材质 | 为 null 时用内置默认材质 |

## 5. 数据是怎么串起来的

```text
贴图 Texture（Color.jpg / Normal.jpg）
   ↓ 被引用
地表图层 TerrainLayer（.terrainlayer：贴图 + 平铺 + 法线）
   ↓ 放进列表
地形数据 TerrainData（.asset：高度图 + 混合图 + 图层列表）
   ↓ 被引用
Terrain 组件（渲染） + TerrainCollider（碰撞）
   ↓ 材质
Material（.mat：Terrain/Lit shader）
   ↓
屏幕上的地面
```

## 6. 常用 API 速查

### 地形数据

```csharp
data.heightmapResolution = 257;          // 2^n+1
data.alphamapResolution  = 256;          // 2^n
data.size = new Vector3(256, 40, 256);   // 宽、高、深（米）
data.terrainLayers = new[] { grass, rock };

data.SetHeights(0, 0, heights);          // 起始索引 + [res,res] 0~1
data.SetAlphamaps(0, 0, splat);          // 起始索引 + [res,res,层数] 权重
data.GetSteepness(nx, ny);               // 坡度 0~90
```

### 场景与组件

```csharp
terrain.SampleHeight(worldPos);          // 相对地形原点的高度
terrain.materialTemplate = mat;          // 指定材质
go.AddComponent<Terrain>();              // 挂组件
```

### 资产

```csharp
AssetDatabase.CreateAsset(obj, path);    // 新建资产
AssetDatabase.LoadAssetAtPath<T>(path);  // 加载
AssetDatabase.FindAssets("t:Prefab");    // 搜索，返回 GUID
AssetDatabase.GUIDToAssetPath(guid);     // GUID → 路径
AssetDatabase.SaveAssets();              // 落盘
```

### 撤销

```csharp
Undo.RecordObject(obj, "名称");          // 改之前记录
Undo.IncrementCurrentGroup();            // 开新组
Undo.CollapseUndoOperations(group);      // 合组（跨组时才需要）
EditorUtility.SetDirty(obj);             // 标记保存
```

## 7. 本项目的文件对应

| 文件 | 是什么 |
|---|---|
| `Assets/Editor/Tools/TerrainGenerator.cs` | 编辑器工具：生成地形 |
| `Assets/Editor/Tools/EnvironmentArtBuilder.cs` | 编辑器工具：材质 + 植被 |
| `Assets/Art/Environment/Textures/` | ambientCG PBR 贴图（CC0） |
| `Assets/Art/Environment/Terrain/` | 生成的地形资产（运行菜单后才出现） |
| `Assets/Art/Environment/Materials/` | 生成的环境材质 |
| `Assets/Art/Environment/Props/` | 生成的树/石/灌木 Prefab |

## 8. 地形生成里用到的数学与属性

| 名词 | 一句话 | 公式 / 取值 |
|---|---|---|
| `Mathf.Clamp01(v)` | 把数夹到 0~1 | 小于 0 取 0，大于 1 取 1 |
| `Mathf.Lerp(a,b,t)` | 按比例 t 在 a、b 之间取值 | `a + (b−a)·t`，**不夹 t** |
| `Mathf.InverseLerp(a,b,v)` | 把 v 从 [a,b] 换算成 0~1 百分比 | `(v−a)/(b−a)`，自动夹 0~1 |
| `Mathf.SmoothStep(0,1,t)` | 把 0~1 变成 S 形曲线 | `3t² − 2t³` |
| `Mathf.PerlinNoise(x,y)` | 0~1 的平滑噪声；同坐标永远同值 | 不是随机数，可复现 |
| `FBM` | 多层 Perlin 叠加（自写函数） | 每层 频率×2、权重×0.5，最后除以权重和 |
| `Vector2.Distance(a,b)` | 两点直线距离 | `√(dx²+dy²)` |
| `tileSize` | 图层贴图每多少**米**重复一次（世界单位，不是 UV） | 草地 10、岩石 22 |
| `UV` | 在贴图上取颜色的坐标，0~1 是整张图 | 地形：`世界坐标 ÷ tileSize` |
| `wrapMode = Repeat` | UV 超过 1 时绕回（平铺） | 不是 Repeat 会被拉边 |
| `normalMapTexture` | 图层的法线贴图；null = 没有凹凸 | 需 NormalMap 导入类型、关 sRGB |
| `normalScale` | 法线强度 | 默认 1 |
| `smoothness` | 光滑度：0 哑光，1 像镜子 | 草地 0.12、岩石 0.18 |
| `metallic` | 金属度 | 0（草/土不是金属） |
| `terrainLayers` 下标 | 0 = 草、1 = 岩；与混合图第三维一一对应 | 顺序写反草岩互换 |
| `GetSteepness(nx,ny)` | 坡度角 0~90° | 15° 以下草、38° 以上岩 |

> 详细推导、三个格子的算例、可调参数见《Unity 地形生成代码笔记》。
