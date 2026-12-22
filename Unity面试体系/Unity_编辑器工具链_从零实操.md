# Unity 编辑器工具链：从零实操

> 概念篇见《Unity 编辑器工具链面试总结（概念级）》。本篇是配套的动手版：每个入口都给完整可运行代码、操作步骤、验收方法和坑。
>
> 没有做过编辑器工具也能照着走：全部代码加起来不到 200 行，一个下午能跑完五个入口。

## 0. 开始前三件事

1. **建 `Assets/Editor` 文件夹**（名字必须叫 `Editor`，大小写敏感）。放在这个文件夹里的脚本只在编辑器里编译，不会进包。
2. 文件顶部 `using UnityEditor;`。引用 `UnityEditor` 的脚本如果放在 `Editor` 文件夹外，打包会直接报错——这是新手第一个坑。
3. 保存脚本后回到 Unity，等右下角编译转圈结束，菜单才会出现。**改编辑器脚本会触发域重载**，已经打开的工具窗口会被关掉，需要重新打开（或自己用 `EditorPrefs`/`ScriptableSingleton` 保存状态）。

建议的目录结构：

```text
Assets/
└─ Editor/
   ├─ 01_MenuItemDemo.cs
   ├─ 02_EditorWindowDemo.cs
   ├─ 03_SpawnPointEditor.cs
   ├─ 04_MinMaxDrawer.cs
   ├─ 05_TextureImportRule.cs
   └─ 06_BatchTools.cs
Assets/
└─ Scripts/
   ├─ SpawnPoint.cs
   └─ MinMaxAttribute.cs
```

## 1. MenuItem：最小可运行的工具

### 解决什么

把“我要手动做 20 次”的事变成一个菜单项。

### 完整代码

```csharp
using UnityEditor;
using UnityEngine;

public static class MenuItemDemo
{
    // 路径里的 / 会自动分级成子菜单
    [MenuItem("Tools/演示/打印选中物体")]
    static void LogSelection()
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected.Length == 0)
        {
            Debug.LogWarning("没有选中任何物体");
            return;
        }

        foreach (GameObject go in selected)
        {
            // 第二个参数是 context，点日志时能 ping 到具体物体
            Debug.Log($"{go.name} 位置={go.transform.position}", go);
        }
    }
}
```

### 操作步骤

1. 在 `Assets/Editor` 下新建 `01_MenuItemDemo.cs`，粘贴代码并保存；
2. 回到 Unity 等编译；
3. 顶部菜单出现 `Tools > 演示 > 打印选中物体`；
4. 在 Hierarchy 里框选几个物体，点这个菜单。

### 验收

- Console 里每个选中物体一行日志，点日志能在 Hierarchy 高亮对应物体；
- 一个都没选时输出警告而不是报错。

### 坑

- 方法**必须是 `static`**；
- 菜单路径不能以 `/` 结尾，不能和已有菜单重名（Unity 会警告并只保留一个）；
- 想加到 Hierarchy 右键菜单，用 `[MenuItem("GameObject/演示/...")]`，但要注意它作用于右键的那个物体，不是选中集合。

### 顺带认识 ContextMenu

`[ContextMenu]` 是加在 MonoBehaviour 方法上的，效果是组件右上角齿轮菜单里多一项，比 MenuItem 更贴近“针对这个组件做点事”：

```csharp
[ContextMenu("重置为默认值")]
void ResetToDefault()
{
    Debug.Log("重置了 " + name);
}
```

它属于运行时特性，不需要 `using UnityEditor`，但只在编辑器里显示。

## 2. EditorWindow：自己开一个工具窗口

### 解决什么

需要一块独立面板做批量操作，`MenuItem` 只能点一下，`EditorWindow` 能持续交互（填参数、看进度、看列表）。

### 完整代码

```csharp
using UnityEditor;
using UnityEngine;

public class SimpleToolWindow : EditorWindow
{
    [MenuItem("Tools/演示/打开工具窗口")]
    static void Open()
    {
        // GetWindow 会复用已经打开的窗口，不会重复创建
        GetWindow<SimpleToolWindow>("演示工具");
    }

    int _count = 10;
    Vector2 _scroll;

    void OnGUI()
    {
        GUILayout.Label("批量创建测试物体", EditorStyles.boldLabel);

        _count = EditorGUILayout.IntSlider("数量", _count, 1, 200);

        if (GUILayout.Button("创建"))
            CreateObjects();

        if (GUILayout.Button("清空演示物体"))
            ClearObjects();

        GUILayout.Space(8);
        GUILayout.Label($"当前场景物体数：{FindObjectsOfType<GameObject>().Length}");
    }

    void CreateObjects()
    {
        Undo.IncrementCurrentGroup();                       // 让整批创建成为一个撤销组
        int group = Undo.GetCurrentGroup();

        for (int i = 0; i < _count; i++)
        {
            var go = new GameObject($"Demo_{i:00}");
            go.transform.position = new Vector3(i % 10, 0, i / 10);
            Undo.RegisterCreatedObjectUndo(go, "批量创建测试物体"); // 必须，否则 Ctrl+Z 撤不掉
        }

        Undo.CollapseUndoOperations(group);                  // 一次 Ctrl+Z 全部回退
    }

    void ClearObjects()
    {
        GameObject[] all = FindObjectsOfType<GameObject>();
        foreach (GameObject go in all)
        {
            if (go.name.StartsWith("Demo_"))
                Undo.DestroyObjectImmediate(go);              // 用 Undo 版本，不要用 DestroyImmediate
        }
    }
}
```

### 操作步骤

1. 新建 `02_EditorWindowDemo.cs`；
2. 菜单 `Tools > 演示 > 打开工具窗口`；
3. 拖滑条到 50，点“创建”。

### 验收

- 场景里出现 `Demo_00`…`Demo_49`，位置排成网格；
- 按一次 `Ctrl+Z`，50 个物体一起消失（这就是 `CollapseUndoOperations` 的作用）；
- 再点“创建”，Ctrl+Z 还能整批撤销。

### 坑

- `OnGUI` **每帧都会调用**，别在里面做 `AssetDatabase.FindAssets` 这种重活，要放到按钮回调里；
- 清空时用 `DestroyImmediate` 会绕过 Undo，用户没法反悔；
- 窗口标题在 `GetWindow<T>(title)` 里给，不是类名。

## 3. CustomEditor：改造组件的 Inspector

### 解决什么

让策划/美术在一个组件面板里看到“该看的字段 + 能点的按钮”，而不是一堆原始字段。

### 先写运行时组件

`Assets/Scripts/SpawnPoint.cs`（注意：**不放 Editor 文件夹**）：

```csharp
using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    [Tooltip("生成区域尺寸")]
    public Vector3 size = Vector3.one;

    [Range(0f, 10f)]
    public float weight = 1f;

    public GameObject prefab;

    public void RandomizeScale()
    {
        transform.localScale = Vector3.one * Random.Range(0.5f, 1.5f);
    }
}
```

### 再写编辑器面板

`Assets/Editor/03_SpawnPointEditor.cs`：

```csharp
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SpawnPoint))]
public class SpawnPointEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();   // 1. 把对象当前值读进 SerializedObject

        SerializedProperty size = serializedObject.FindProperty("size");
        SerializedProperty weight = serializedObject.FindProperty("weight");
        SerializedProperty prefab = serializedObject.FindProperty("prefab");

        EditorGUILayout.PropertyField(size);
        EditorGUILayout.PropertyField(weight);
        EditorGUILayout.PropertyField(prefab);

        EditorGUILayout.Space(6);
        if (GUILayout.Button("随机缩放"))
        {
            // 多选时 target 只有一个，targets 才是全部
            foreach (Object obj in targets)
            {
                var spawn = (SpawnPoint)obj;
                Undo.RecordObject(spawn.transform, "随机缩放");
                spawn.RandomizeScale();
                EditorUtility.SetDirty(spawn);   // 不 SetDirty，改动可能不保存
            }
        }

        serializedObject.ApplyModifiedProperties(); // 2. 写回对象，并自动记录 Prefab Override
    }
}
```

### 操作步骤

1. 场景里建一个空物体，加 `SpawnPoint` 组件；
2. 回到 Inspector，看到的是自定义面板：三个字段 + 一个按钮；
3. 改 `weight`，按 `Ctrl+Z`；
4. 复制一个 `SpawnPoint`，两个都选上，点“随机缩放”。

### 验收

- 改字段能 `Ctrl+Z` 回退；
- 多选时点按钮，两个物体都被缩放；
- 把 `SpawnPoint` 存成 Prefab，再改实例的 `weight`，Inspector 里字段左侧出现**蓝色竖线**（Override 标记），右键能 Revert——这说明 `SerializedProperty` + `ApplyModifiedProperties` 把 Override 记录对了。

### 坑

- `target` 是单个对象，多选编辑必须用 `targets`；
- 自己改字段后不 `SetDirty`，切场景就丢；
- 直接 `((SpawnPoint)target).size = ...` 而不走 SerializedProperty，撤销和 Override 都会失效；
- `serializedObject.Update()` 和 `ApplyModifiedProperties()` 要成对出现。

## 4. PropertyDrawer：改一个字段长什么样

### 解决什么

字段级复用。比如全工程有 30 个 `float` 都需要 0~100 的滑条，不想给每个组件都写一遍 Inspector。

### 先写特性

`Assets/Scripts/MinMaxAttribute.cs`：

```csharp
using UnityEngine;

public class MinMaxAttribute : PropertyAttribute
{
    public readonly float Min;
    public readonly float Max;

    public MinMaxAttribute(float min, float max)
    {
        Min = min;
        Max = max;
    }
}
```

### 再写绘制器

`Assets/Editor/04_MinMaxDrawer.cs`：

```csharp
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(MinMaxAttribute))]
public class MinMaxDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        var attr = (MinMaxAttribute)attribute;

        if (property.propertyType == SerializedPropertyType.Float)
        {
            property.floatValue = EditorGUI.Slider(
                position, label, property.floatValue, attr.Min, attr.Max);
        }
        else
        {
            // 不是 float 就退回默认画法，避免把 int 字段画坏
            EditorGUI.PropertyField(position, property, label);
        }
    }
}
```

用法：

```csharp
public class Turret : MonoBehaviour
{
    [MinMax(0f, 100f)]
    public float fireRate = 10f;
}
```

### 验收

- `Turret` 的 Inspector 里 `fireRate` 变成 0~100 的滑条；
- 把滑条拖到 120 之外的输入框直接输数字，值会被夹回范围（`EditorGUI.Slider` 自带夹取）。

### 坑

- 一个 Drawer 会对**所有**用这个特性的字段生效，包括数组元素；
- 多行内容要重写 `GetPropertyHeight`，否则会被裁掉；
- 字段类型不是 float 时一定要兜底，否则 Inspector 会画错或报错。

## 5. AssetPostprocessor：导入时自动干活

### 解决什么

美术每拖一张图进来都要手动设 Sprite、关 mipmap、调压缩，一天几十次；用导入钩子一次规则全搞定。

### 完整代码

`Assets/Editor/05_TextureImportRule.cs`：

```csharp
using UnityEditor;
using UnityEngine;

public class TextureImportRule : AssetPostprocessor
{
    // 贴图导入前调用（每次导入都会走）
    void OnPreprocessTexture()
    {
        // assetPath 是 "Assets/..." 形式的相对路径，永远用 / 分隔
        if (!assetPath.Contains("/Art/UI/"))
            return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.spritePixelsPerUnit = 100f;

        Debug.Log($"[导入规则] 处理了 {assetPath}");
    }

    // 一批资源导入完成后调用，适合做跨资产检查
    void OnPostprocessAllAssets(string[] imported, string[] deleted,
                                string[] moved, string[] movedFrom)
    {
        foreach (string path in imported)
        {
            if (path.EndsWith(".prefab"))
                Debug.Log($"[导入规则] 新 Prefab：{path}");
        }
    }
}
```

### 操作步骤

1. 新建 `Assets/Art/UI/` 目录；
2. 拖一张 png 进去；
3. 选中它看 Inspector：Texture Type 已经是 Sprite，Mipmap 已关。

### 验收

- Console 出现 `[导入规则] 处理了 Assets/Art/UI/xxx.png`；
- 手动把类型改回 Default，右键 `Reimport`，又变回 Sprite——说明每次重新导入都会应用规则。

### 坑

- **改 `importer` 的设置不会自动生效**。上面的写法在 `OnPreprocessTexture` 里改是生效的（因为还没导入）；如果在 `OnPostprocessTexture` 里改，必须 `importer.SaveAndReimport()` 或 `AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate)`；
- `assetPath` 与 `assetImporter.assetPath` 是相对路径，判断目录用 `/Art/UI/` 而不是盘符绝对路径；
- 规则写错会反复触发导入（改设置 → 触发导入 → 又改设置），先在小目录上试。

## 6. SerializedObject + Undo：批量修改的正确姿势

### 解决什么

选中 200 个物体，统一改名/改材质/加组件，而且能一次撤销。

### 完整代码

`Assets/Editor/06_BatchTools.cs`：

```csharp
using UnityEditor;
using UnityEngine;

public static class BatchTools
{
    [MenuItem("Tools/演示/批量重命名选中物体")]
    static void BatchRename()
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected.Length == 0) return;

        // 一次记录全部对象，形成单个撤销步
        Undo.RecordObjects(selected, "批量重命名");

        for (int i = 0; i < selected.Length; i++)
        {
            selected[i].name = $"Prop_{i:00}";
            EditorUtility.SetDirty(selected[i]);
        }
    }

    [MenuItem("Tools/演示/给选中物体加 Rigidbody")]
    static void AddRigidbody()
    {
        foreach (GameObject go in Selection.gameObjects)
        {
            if (go.GetComponent<Rigidbody>() != null) continue;  // 幂等：已经有了就跳过

            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.None);
            Undo.AddComponent<Rigidbody>(go);                    // 用 Undo 版 AddComponent
        }
    }
}
```

### 验收

- 选中 5 个物体点“批量重命名”，全部变成 `Prop_00`…`Prop_04`；
- `Ctrl+Z` 一次全部改回原名；
- 连点两次“加 Rigidbody”，不会出现第二个 Rigidbody（幂等）。

### 要点

- `Undo.RecordObjects` 一次记录整个数组，比循环 `RecordObject` 更干净；
- 修改组件字段时，`RecordObject` 要传**组件**，不是 `GameObject`；
- 加/删组件用 `Undo.AddComponent` / `Undo.DestroyObjectImmediate`，不要用 `DestroyImmediate`。

## 7. AssetDatabase：扫描和批量改资产

### 解决什么

工具要“全工程找一遍”，而不是只看当前场景。

### 完整代码（接在 06 里）

```csharp
[MenuItem("Tools/演示/检查 Prefab 空脚本")]
static void CheckMissingScripts()
{
    // t: 是类型过滤；也可以 l:Label 过滤，或用路径限定范围
    string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
    int broken = 0;

    foreach (string guid in guids)
    {
        string path = AssetDatabase.GUIDToAssetPath(guid);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) continue;

        Component[] components = prefab.GetComponentsInChildren<Component>(true);
        foreach (Component c in components)
        {
            if (c != null) continue;

            Debug.LogWarning($"发现空脚本：{path}", prefab);
            broken++;
            break;
        }
    }

    Debug.Log($"扫描 {guids.Length} 个 Prefab，{broken} 个存在空脚本");
}
```

### 验收

- 故意删掉某个 Prefab 上脚本的源文件（或把脚本改成另一个类名），点菜单；
- Console 里出现该 Prefab 的警告，点日志能在 Project 里定位到它。

### 要点

- `FindAssets` 返回的是 **GUID 数组**，不是路径，必须 `GUIDToAssetPath` 转一次；
- `LoadAssetAtPath<T>` 只加载，不改动；要改资产本体用 `PrefabUtility.LoadPrefabContents` + `SaveAsPrefabAsset`，别直接改场景实例；
- 批量改完记得 `AssetDatabase.SaveAssets()`。

## 8. 把五个入口串成一个小案例

面试需要的不是五个 API，而是**一个能讲 3 分钟的工具**。把上面拼起来就是：

```text
问题：美术拖进来的 UI 图规格不统一，Prefab 里还有空脚本，每次提测才发现
做法：AssetPostprocessor 统一 UI 图导入设置
      + MenuItem/EditorWindow 在提交前扫描空脚本和命名
      + 批量修复带 Undo
效果：单张图处理时间从 X 分钟降到 0，提测前空脚本问题清零
```

讲的时候按「谁在用、原来怎么做、现在怎么做、省了多少」四句话走，比列 API 有说服力。

## 9. 验证清单（亲手确认，别只看代码）

- [ ] 菜单出现，点击有输出；
- [ ] `Ctrl+Z` 能撤销工具做的事；
- [ ] 多选时工具作用于全部对象；
- [ ] 改 Prefab 实例字段后出现 Override 蓝线，能 Revert；
- [ ] 导入规则在新增/重导入时都触发；
- [ ] 重复执行工具结果不变（幂等）。

六条全过，就说明你理解了编辑器扩展的骨架，而不只是抄了代码。

## 10. 常见坑速查

| 现象 | 原因 | 解决 |
|---|---|---|
| 打包报错找不到 UnityEditor | 编辑器脚本放在 Editor 文件夹外 | 移到 `Assets/Editor` 或用 asmdef 限制平台 |
| Ctrl+Z 撤销不了 | 直接用 `DestroyImmediate`/改字段 | 用 `Undo.*` 系列 API |
| 改了字段重启就丢 | 没 `EditorUtility.SetDirty` | 改完 SetDirty |
| 多选只改了一个 | 只处理了 `target` | 遍历 `targets` |
| Prefab 满屏 Override | 直接改实例字段 | 改 Prefab 资产本体 |
| 导入设置不生效 | 在 Post 阶段改了 importer | `SaveAndReimport` / `ImportAsset(ForceUpdate)` |
| Inspector 卡顿 | `OnGUI` 里 `new SerializedObject` | 缓存或复用 |
| 工具点两次结果翻倍 | 没做存在性判断 | 加幂等检查 |

## 11. 和概念篇的分工

- 概念篇回答“有哪些入口、分别解决什么、面试怎么答”；
- 本篇回答“怎么写出第一个、放到哪、怎么确认它对”；
- 真要继续深入，下一步是 `EditorWindow` + `UI Toolkit`（`CreateGUI`）和批处理构建（`-executeMethod`），那属于工程化专题的范畴。
