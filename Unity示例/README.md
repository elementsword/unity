# Unity 示例索引

## 对象池

- [SimpleGameObjectPool.cs](./对象池/SimpleGameObjectPool.cs)：使用队列缓存 GameObject；需要时获取，用完后禁用并归还。

## 编辑器工具链（MenuItem / EditorWindow / CustomEditor / PropertyDrawer / AssetPostprocessor）

- [00_README.md](./编辑器工具/00_README.md)：五个入口的对照表、放置位置、使用步骤与统一验收清单。
- [01_MenuItemDemo.cs](./编辑器工具/01_MenuItemDemo.cs)：菜单命令、校验函数（变灰）、批量改名、GameObject 右键菜单。
- [02_EditorWindowDemo.cs](./编辑器工具/02_EditorWindowDemo.cs)：独立工具窗口、滑条、进度条、Undo 分组与合并、EditorPrefs 记忆。
- [03_SpawnPoint.cs](./编辑器工具/03_SpawnPoint.cs)：被编辑的运行时组件（size / weight / radius / prefab）。
- [04_SpawnPointEditor.cs](./编辑器工具/04_SpawnPointEditor.cs)：CustomEditor 自定义 Inspector + Scene 视图手柄。
- [05_MinMaxAttribute.cs](./编辑器工具/05_MinMaxAttribute.cs)：PropertyAttribute 特性，只携带 min/max 参数。
- [06_MinMaxDrawer.cs](./编辑器工具/06_MinMaxDrawer.cs)：PropertyDrawer 把带特性的字段画成滑条。
- [07_TextureImportRule.cs](./编辑器工具/07_TextureImportRule.cs)：AssetPostprocessor 贴图/模型导入规范。
- [08_BatchTools.cs](./编辑器工具/08_BatchTools.cs)：AssetDatabase 全工程扫描、批量改名/加组件/重置 Transform。

> 编辑器工具放在 `Assets/Editor`，运行时组件（03、05）放在 `Assets/Scripts`；这两类混放会导致打包报错。

## 几何检测

- [PointInPolygonExample.cs](./几何检测/PointInPolygonExample.cs)：不依赖 PolygonCollider2D，使用局部顶点、边界检测和射线奇偶规则判断点击点是否位于简单多边形内。

## UGUI 基础控件

- [ToggleIsOnExample.cs](./UGUI/基础控件/ToggleIsOnExample.cs)：Toggle 的 `isOn`、事件监听、无通知赋值和 PlayerPrefs 保存示例。

## UGUI 与 xLua 案例

### UI 防点击穿透

- [xLua_UI防点击穿透详解.md](./UGUI/xLua案例/xLua_UI防点击穿透详解.md)：案例原理和常见问题。
- [Case1_UI防点击穿透_注释版.lua](./UGUI/xLua案例/Case1_UI防点击穿透_注释版.lua)：Lua 侧输入、UI 判断和物体点击流程。
- [CheckIsClickUI_注释版.cs](./UGUI/xLua案例/CheckIsClickUI_注释版.cs)：C# 侧 GraphicRaycaster 与 PhysicsRaycaster 检测。

### 圆形图片

- [Case2_圆形图片_注释版.lua](./UGUI/xLua案例/Case2_圆形图片_注释版.lua)：从 Lua 创建圆形 Image。
- [CircleImage_注释修正版.cs](./UGUI/xLua案例/CircleImage_注释修正版.cs)：通过 `OnPopulateMesh`、顶点和 UV 生成圆形 UI。

### 技能 CD

- [Case3_技能CD_原码注释版.lua](./UGUI/xLua案例/Case3_技能CD_原码注释版.lua)：用时间更新技能 CD 百分比。
- [CircleImage_技能CD_原码注释版.cs](./UGUI/xLua案例/CircleImage_技能CD_原码注释版.cs)：根据百分比重建圆形网格并改变顶点颜色。
- [CircleImage_技能CD_修正版.cs](./UGUI/xLua案例/CircleImage_技能CD_修正版.cs)：保持原案例的单层三角扇结构，只在循环外添加一次圆心，循环中按 `percent` 修改圆周顶点颜色，所有三角形共用同一个圆心。

### 伪 3D 循环滚动图

- [Case5_3D循环滚动图_注释版.lua](./UGUI/xLua案例/Case5_3D循环滚动图_注释版.lua)：xLua 动态创建轮播根节点、RectTransform 和 C# 组件，并修正原代码的 Lua 全局变量问题。
- [Scroll3DImage_原码注释版.cs](./UGUI/xLua案例/Scroll3DImage_原码注释版.cs)：按原案例流程注释 Item 创建、分段位置、缩放、兄弟顺序和拖拽换位，同时标出缺失依赖与明显逻辑问题。

> xLua 案例依赖项目中的 xLua 环境和对应 C# 类型，不能当作完全独立的 Unity 脚本直接运行。
