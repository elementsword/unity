# Unity 编辑器工具链：机制与问答补遗

> 配套：《Unity 编辑器工具链面试总结（概念级）》《Unity 编辑器工具链：从零实操》、`Unity示例/编辑器工具/` 下的 9 个文件。
> 本篇收录概念篇没展开、实操篇没细讲的机制与追问，按“对象关系 → 数据流 → Undo → Prefab 覆盖 → 场景绘制 → 资产库 → 导入概念”排列。

## 1. 四个对象的关系

写自定义 Inspector 时，始终在跟四个东西打交道：

| 名字 | 类型 | 活在哪 | 角色 |
|---|---|---|---|
| `SpawnPoint` | `MonoBehaviour` | 场景 / Prefab（运行时也在） | **真数据**：字段值存在它身上 |
| `SpawnPointEditor` | `Editor` | 只在编辑器 | **界面程序**：选中组件时由 Unity 创建 |
| `serializedObject` | `SerializedObject` | 只在编辑器 | **工作副本**：包住 target 的序列化数据 |
| `SerializedProperty` | `SerializedProperty` | 只在编辑器 | **字段句柄**：副本里的一个节点 |

```text
GameObject ──挂着──▶ SpawnPoint（真数据）
                        ▲ target / targets
                        │
                  SpawnPointEditor（Unity 选中时创建）
                        │ 属性 serializedObject
                        ▼
                  SerializedObject（副本 + 待提交修改）
                        │ 树形包含
                        ▼
        SerializedProperty（size / weight / radius / prefab）
```

数量关系：

- 1 个 `Editor` 实例 ↔ 1 个 `SerializedObject`；
- 1 个 `SerializedObject` ↔ 1 个或多个 `SpawnPoint`（多选）；
- 1 个 `SerializedObject` ↔ 多个 `SerializedProperty`（每个可序列化字段一个节点）。

验证代码：

```csharp
Debug.Log(target.GetType());                            // SpawnPoint
Debug.Log(serializedObject.GetType());                  // UnityEditor.SerializedObject
Debug.Log(serializedObject.targetObject == target);     // True
Debug.Log(size.serializedObject == serializedObject);   // True
Debug.Log(size.propertyPath);                           // "size"
```

`target` 是真人，`serializedObject` 是交给编辑器的档案袋——**类型不同，指向同一对象**。

## 2. 数据流：读、改、写三阶段

```text
① Update()          对象 → 副本（丢弃未提交修改）
② PropertyField     画控件 + 用户输入写进副本
③ ApplyModifiedProperties()  副本 → 对象（并登记 Undo / Prefab Override）
```

三条容易记错的结论：

1. **`PropertyField` 既是“画”也是“收输入”**：IMGUI 立即模式下 “画” 和 “改” 发生在同一次调用里，只是不同事件；
2. **没有输入时它不改值**：Layout 阶段只算位置，Repaint 阶段只画，只有鼠标/键盘事件才写副本；
3. **Apply 要在“有人读对象”之前**：按钮里读 `sp.size` 读的是对象，不 Apply 就是旧值。

## 3. `propertyType` 由谁决定

`property.propertyType` 是 Unity 序列化系统按**字段的 C# 声明类型**填的枚举：

| 字段类型 | `propertyType` | 控件 |
|---|---|---|
| `int` | `Integer` | `IntField` / `IntSlider` |
| `float` | `Float` | `FloatField` / `Slider` |
| `bool` | `Boolean` | `Toggle` |
| `string` | `String` | `TextField` |
| `enum` | `Enum`（不是 Integer） | `EnumPopup` |
| `Color` / `Vector3` | `Color` / `Vector3` | 对应字段控件 |
| `GameObject` / 组件 | `ObjectReference` | `ObjectField` |
| 数组/List 长度 | `ArraySize` | 数组控件内部 |
| `[Serializable]` 类 | `Generic` | 展开子属性 |

所以 Drawer 里必须先判类型再选控件；`property.type`（字符串，如 `"float"`）适合调试打印，`propertyType` 才适合分支。

## 4. Undo：记录与组

### 4.1 模型

```text
撤销组（Group）
 ├─ 记录（Record）
 └─ 记录
Ctrl+Z 撤销的是「一个组」，不是「一条记录」
```

### 4.2 四个 API 的分工

| API | 作用 | 产生/改变 |
|---|---|---|
| `Undo.RegisterCreatedObjectUndo(obj, name)` | 登记“创建” | 产生一条记录 |
| `Undo.RecordObject(s)(obj, name)` | 记录“修改前状态” | 产生一条记录 |
| `Undo.IncrementCurrentGroup()` | 开新组（组号 +1） | 不产生记录 |
| `Undo.GetCurrentGroup()` | 读当前组号 | 只读 |
| `Undo.CollapseUndoOperations(group)` | 把该组号之后的**组**合并 | 压缩，不新增 |

### 4.3 什么时候需要 Collapse

```text
一条记录            → 不用管
多条记录、同一组    → 不用管（一次 Ctrl+Z 全撤）
多条记录、跨了组    → 需要 Collapse
```

跨组常见于：多次 `IncrementCurrentGroup`、工具分多步/多帧完成、混用多种 Undo API。

### 4.4 什么时候需要 Increment

**任何“用户触发、会修改数据”的工具，开头都开新组。**

不开的风险不是“要按多次”，而是**范围污染**：记录落进当前组，而这个组里可能已经有用户上一个操作，Ctrl+Z 会一起撤销。

模板：

```csharp
Undo.IncrementCurrentGroup();
Undo.SetCurrentGroupName("批量重命名");
int group = Undo.GetCurrentGroup();      // 需要 Collapse 时才取

Undo.RecordObjects(targets, "批量重命名");   // 改之前记录
foreach (var go in targets) { /* 修改 */ EditorUtility.SetDirty(go); }

// Undo.CollapseUndoOperations(group);   // 只有跨组才需要
```

## 5. Prefab 属性覆盖表

### 5.1 实例 = 模板 + 差异

```text
Prefab 源（.prefab）
   │ 实例化
   ▼
场景实例 = 指向源的引用 + 差异表
              ├─ 属性覆盖表（PropertyModifications）
              └─ 结构差异（added / removed 组件、子物体）
```

属性覆盖表每条是 `target + propertyPath + value`，场景 YAML 里能直接看到：

```yaml
m_Modifications:
- target: {fileID: 1234567}
  propertyPath: m_LocalScale.x
  value: 2
  objectReference: {fileID: 0}
```

Vector3 会拆成 x/y/z 三行——**覆盖按属性路径记，不按组件记**。

### 5.2 什么时候要 `RecordPrefabInstancePropertyModifications`

| 你做的操作 | 需要吗 | 谁登记 |
|---|---|---|
| 改字段 / Transform 的 pos、rot、scale | ✅ 需要（目标是 Prefab 实例时） | 手动补 |
| 通过 `SerializedProperty` + `Apply` 改 | ❌ 不需要 | Apply 自动 |
| 增删组件 | ❌ 不需要 | `Undo.AddComponent` / `Undo.DestroyObjectImmediate` |
| 增删子物体 | ❌ 不需要 | `Undo.RegisterCreatedObjectUndo` / `Undo.DestroyObjectImmediate` |
| 改父子关系 | ❌ 不需要 | `Undo.SetTransformParent` |
| 改对象名 | ❌ 不需要 | 名字随实例保存，不走属性覆盖 |
| 只读扫描 | ❌ 不需要 | — |

判断口诀：**“值变了”要它，“结构变了”不要它。**

```csharp
if (PrefabUtility.IsPartOfPrefabInstance(go))
    PrefabUtility.RecordPrefabInstancePropertyModifications(go);
```

## 6. Scene 视图：`OnSceneGUI` 与 `Handles`

`Editor` 里的 `OnSceneGUI()` 不是 `override`，是**消息方法**（按名字调用）。它在对象被选中时、Scene 视图每次重绘时执行。

```csharp
void OnSceneGUI()
{
    var sp = target as SpawnPoint;
    if (sp == null) return;

    Handles.color = new Color(1f, 0.8f, 0.2f, 0.7f);
    Handles.DrawWireCube(sp.transform.position, sp.size);          // 世界空间线框立方体

    Handles.color = Color.cyan;
    Handles.DrawWireDisc(sp.transform.position, Vector3.up, sp.radius);  // 平面圆（不是圆柱）
}
```

要点：

- `DrawWireDisc(center, normal, radius)` 画的是**平面圆**，`normal` 决定它朝哪躺；要圆柱得用两个圆 + 四条线拼；
- 坐标默认是世界坐标；要局部坐标改 `Handles.matrix`；
- 加可拖拽手柄：

```csharp
EditorGUI.BeginChangeCheck();
Vector3 pos = Handles.PositionHandle(sp.transform.position, Quaternion.identity);
if (EditorGUI.EndChangeCheck())
{
    Undo.RecordObject(sp.transform, "移动 SpawnPoint");   // 改之前记录
    sp.transform.position = pos;
    EditorUtility.SetDirty(sp);
}
```

对比 `OnDrawGizmos`：写在组件里、只能画 `Gizmos`、不能交互；`OnSceneGUI` 写在 Editor 里、可画 `Handles`、可拖拽。

## 7. AssetDatabase：批量操作的正确姿势

### 7.1 GUID 与路径

```csharp
string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });  // 返回 GUID
string path = AssetDatabase.GUIDToAssetPath(guids[0]);                      // GUID → 路径
var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);               // 按路径加载
```

- GUID 在改名/移动后不变，是资产的真正身份；路径只是展示用；
- 反向：`AssetDatabase.AssetPathToGUID(path)`。

### 7.2 过滤器语法

```text
t:Prefab            类型
l:Boss              标签
Player              名称/路径包含
t:Prefab Boss       多条件为“与”
```

`FindAssets` 是**扫库**操作，大工程耗时明显；缩小 `searchInFolders`、避免在 `OnGUI` 里调用、结果缓存。

### 7.3 大量操作要包裹

```csharp
AssetDatabase.StartAssetEditing();
try
{
    foreach (string p in paths) AssetDatabase.ImportAsset(p);
}
finally
{
    AssetDatabase.StopAssetEditing();   // 必须调用，否则导入队列一直挂起
    AssetDatabase.SaveAssets();
}
```

### 7.4 改 Prefab 要改资产本体

```csharp
GameObject contents = PrefabUtility.LoadPrefabContents(path);
try
{
    contents.transform.localScale = Vector3.one;
    PrefabUtility.SaveAsPrefabAsset(contents, path);
}
finally
{
    PrefabUtility.UnloadPrefabContents(contents);
}
```

直接改场景实例只会产生一堆 Override，Prefab 源本身没变。

## 8. 导入相关概念（mipmap / PPU）

这两个是 `AssetPostprocessor` 里最常被追问的“为什么要这么设”。

### 8.1 mipmap

导入时额外生成一串逐级缩小的副本（1/2、1/4…）；远处/斜视角采样低层级，避免摩尔纹和闪烁。代价：内存约 +33%。

| 资源 | 建议 | 原因 |
|---|---|---|
| UI 图 | 关 | 基本 1:1 显示，开了可能变糊、白占内存 |
| 3D 贴图 | 开 | 会被缩小显示，需要抗锯齿 |
| 世界空间 UI | 视情况 | 会被拉远时可开 |

### 8.2 PPU（Pixels Per Unit）

“多少像素算 1 个 Unity 单位”。

```text
世界尺寸 = 图片像素尺寸 ÷ PPU
```

- 默认 100：100×100 的图 = 1×1 单位；
- 影响 Sprite 世界大小、Collider2D、正交相机可视范围；
- UI 里与 Canvas Scaler 的 **Reference Pixels Per Unit** 配对：两者一致时，“Set Native Size” 得到像素尺寸；
- 关键不是选哪个值，而是**全项目统一**；图集内更要统一。

## 9. 常见错误速查

| 现象 | 原因 | 解决 |
|---|---|---|
| 面板字段不显示 | `FindProperty` 返回 null（私有无特性/名字错/属性而非字段） | 检查序列化规则 |
| 改了字段没保存 | 没 `SetDirty` | 改完 SetDirty |
| Ctrl+Z 撤不掉 | 直接 `DestroyImmediate` / 没 `RecordObject` | 用 `Undo.*` |
| 按钮读到旧值 | `Apply` 在按钮之后 | Apply 提前 |
| 多选只改一个 | 只用 `target` | 遍历 `targets`，并加 `[CanEditMultipleObjects]` |
| Prefab 蓝线不出现 | 没 `RecordPrefabInstancePropertyModifications` | 属性修改时补上 |
| 导入设置不生效 | 在 Post 阶段改 importer | `SaveAndReimport` |
| 打包报错找不到 UnityEditor | 编辑器脚本不在 `Editor` 程序集 | 移入 `Assets/Editor` |
| Inspector 卡顿 | `OnGUI` 里做重活 / 每帧 new SerializedObject | 移到按钮回调、缓存 |
| 复制 GUID 当路径 | `FindAssets` 返回 GUID | `GUIDToAssetPath` |

## 10. 自测题

1. `serializedObject` 和 `target` 是同一个东西吗？为什么？
2. `PropertyField` 只负责画吗？用户输入在哪一步写进数据？
3. `Update` 和 `ApplyModifiedProperties` 各是什么方向？少了会怎样？
4. 一次 `RecordObjects` 产生几条记录？需要 Collapse 吗？
5. 什么时候必须 `IncrementCurrentGroup`？
6. 改名、加组件、改 Transform，哪几个需要 `RecordPrefabInstancePropertyModifications`？
7. `OnSceneGUI` 为什么不能写 `override`？
8. `FindAssets` 返回什么？下一步必须做什么？
9. UI 图为什么关 mipmap？PPU 与 Canvas 的 Reference PPU 是什么关系？

## 参考资料

- [Unity Manual：Extending the Editor](https://docs.unity3d.com/2022.3/Documentation/Manual/ExtendingTheEditor.html)
- [Unity Scripting API：SerializedObject](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/SerializedObject.html)
- [Unity Scripting API：Undo](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Undo.html)
- [Unity Scripting API：PrefabUtility](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/PrefabUtility.html)
- [Unity Scripting API：AssetDatabase](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/AssetDatabase.html)
