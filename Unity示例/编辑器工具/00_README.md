# 编辑器工具链示例（可直接阅读 / 可放进工程）

这组文件对应面试专题 27《编辑器工具链》的五个入口，每个文件都是**独立可读、带逐行注释**的示例。

配套文档（在 `Unity面试体系/`）：

- 《Unity 编辑器工具链面试总结（概念级）》——五个入口、三个机制、面试问答；
- 《Unity 编辑器工具链：从零实操》——操作步骤与验收；
- 《Unity 编辑器工具链：机制与问答补遗》——对象关系、Undo 记录与组、Prefab 覆盖表、Scene 手柄、AssetDatabase 细节、mipmap/PPU。

## 文件与入口对照

| 文件 | 对应入口 | 放哪里 | 干什么 |
|---|---|---|---|
| `01_MenuItemDemo.cs` | `[MenuItem]` | `Assets/Editor/` | 顶部菜单命令、校验函数、批量改名 |
| `02_EditorWindowDemo.cs` | `EditorWindow` | `Assets/Editor/` | 独立工具窗口、滑条、进度条、撤销分组 |
| `03_SpawnPoint.cs` | 运行时组件 | `Assets/Scripts/` | 被编辑的数据（size/weight/prefab） |
| `04_SpawnPointEditor.cs` | `[CustomEditor]` | `Assets/Editor/` | 自定义 Inspector 面板 + 场景手柄 |
| `05_MinMaxAttribute.cs` | `PropertyAttribute` | `Assets/Scripts/` | 字段特性（携带 min/max 参数） |
| `06_MinMaxDrawer.cs` | `[CustomPropertyDrawer]` | `Assets/Editor/` | 把字段画成滑条 |
| `07_TextureImportRule.cs` | `AssetPostprocessor` | `Assets/Editor/` | 导入时自动设置贴图/模型 |
| `08_BatchTools.cs` | `MenuItem` + `AssetDatabase` | `Assets/Editor/` | 全工程扫描、批量操作 |

## 使用步骤

1. 在工程里建两个文件夹：`Assets/Editor`、`Assets/Scripts`（名字必须完全一致，`Editor` 决定“不进包”）；
2. 按上表把文件复制进去（**03/05 是运行时代码，不能放 Editor**）；
3. 回到 Unity，等编译完成，顶部出现 `Tools > 编辑器示例`；
4. 逐个点开验证，见下面的清单。

## 统一验收清单

- [ ] 菜单出现，点击有输出；
- [ ] 工具窗口拖到 50 点创建 → 按**一次** Ctrl+Z，50 个物体一起消失；
- [ ] 自定义 Inspector：改字段能 Ctrl+Z，多选两个能一起改；
- [ ] 改 Prefab 实例的字段 → 出现 Override 蓝线，右键能 Revert；
- [ ] `[MinMax]` 字段显示成滑条，输入超范围会被夹回；
- [ ] 拖一张 png 进 `Assets/Art/UI/` → 自动变成 Sprite；
- [ ] 批量工具重复点两次结果不变（幂等）。

## 阅读顺序

```text
01 菜单（最快看到效果）
→ 02 窗口（学 IMGUI 与 Undo 分组）
→ 03 + 04 组件面板（学 SerializedObject 三步）
→ 05 + 06 字段绘制（学 PropertyDrawer）
→ 07 导入管线（工程价值最高）
→ 08 批处理（把前五个串起来）
```

## 注意

- 这些文件依赖 `UnityEditor`，**只能在编辑器里编译**，放进 Player 构建会报错；
- 示例里的 `RandomScale()`、`MinMax` 等名字是自洽的，改名时要同步改引用；
- 08 的批量改名/加组件会真的改场景，先用空场景试。
