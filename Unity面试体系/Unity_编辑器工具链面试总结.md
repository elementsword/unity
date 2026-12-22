# Unity 编辑器工具链面试总结（概念级）

> 一句话：编辑器工具链就是用 `UnityEditor` 的扩展点，把“人手工点几十次”的重复劳动变成“点一次按钮”或“导入时自动完成”。

本篇按**概念级**整理：知道有哪些扩展点、各自解决什么问题、面试怎么答即可，不含完整实操工程。真正要动手时，按第 2 节的入口挑一个写最小例子。

## 1. 面试官到底在问什么

“做过工具吗”背后是三件事：

1. **你发现过重复劳动吗**——有没有主动把“每次导入模型都要手动改缩放/材质/碰撞”这类事自动化；
2. **你懂不懂编辑器的数据模型**——`SerializedObject`、Undo、`AssetDatabase`、Prefab Override 这些是 Unity 编辑器扩展的地基；
3. **工具能不能给别人用**——策划/美术用的时候会不会误操作、会不会把工程搞坏。

所以回答时不要只报 API 名，要按「谁在用 → 原来怎么做 → 现在怎么做 → 省了多少」讲。

## 2. 五个扩展入口（按使用频率排）

| 入口 | 用来做什么 | 典型场景 |
|---|---|---|
| `[MenuItem]` | 顶部菜单 / 右键菜单加一项 | “Tools/检查缺失脚本”、批量重命名 |
| `EditorWindow` | 独立工具窗口 | 关卡编辑面板、资源检查器、配置表生成器 |
| `CustomEditor` + `OnInspectorGUI` | 改造某个组件的 Inspector | 让策划在 Inspector 里点按钮填数据 |
| `PropertyDrawer` | 只改造某个类型/字段的绘制 | 让 `Vector3` 显示成三格、给 ID 字段加校验 |
| `AssetPostprocessor` | 资源导入管线挂钩子 | 模型导入自动设缩放、贴图自动设压缩 |

另外三个常被忽略但很重要：

- `AssetModificationProcessor`：拦截“保存资产”，可以强制某些文件只读、或在保存前做检查；
- `[InitializeOnLoad]`：编辑器加载/脚本重编译后自动执行一次，适合注册全局回调；
- `EditorApplication.delayCall`：把操作推迟到当前编辑器帧结束，避免在导入过程中改资产导致报错。

## 3. 核心机制一：SerializedObject 与 SerializedProperty

为什么不能直接 `target.speed = 10`？

```csharp
// 只用于理解，不建议这样写
((MyComponent)target).speed = 10;
```

直接改字段会丢掉编辑器的一整套机制：

- **撤销（Undo）失效**：Ctrl+Z 回不去；
- **多选编辑失效**：`targets` 里多个对象只改了一个；
- **Prefab Override 不记录**：改的是实例，Prefab 那边不知道；
- **延迟应用失效**：值改了但资产没标记 dirty，切场景就丢。

正确姿势（`Editor` 基类里自带 `serializedObject`）：

```csharp
public override void OnInspectorGUI()
{
    serializedObject.Update();                     // 从对象读回当前值

    SerializedProperty speed = serializedObject.FindProperty("speed");
    EditorGUILayout.PropertyField(speed);          // 自动处理撤销、多选、Override

    serializedObject.ApplyModifiedProperties();    // 写回对象
}
```

`PropertyDrawer` 里没有现成的 `serializedObject`，要自己 `new SerializedObject(property.serializedObject.targetObject)`；在 `OnGUI` 里每帧 new 会有开销，常见做法是缓存或直接用 `SerializedProperty` 重载。

## 4. 核心机制二：Undo

编辑器里一切“会改变资产数据”的操作都应该可撤销：

```csharp
Undo.RecordObject(component, "批量改速度");
component.speed = 10;
EditorUtility.SetDirty(component);     // 告诉编辑器“这个对象脏了，需要保存”

// 创建/销毁对象用专门的 API
GameObject go = new GameObject("Spawn");
Undo.RegisterCreatedObjectUndo(go, "创建物体");
Undo.AddComponent<Rigidbody>(go);
Undo.DestroyObjectImmediate(go);
```

两个概念要分清：

- `Undo.RecordObject`：记录“改之前的值”，用于字段修改；
- `EditorUtility.SetDirty`：标记资产需要保存。**两者都不能省**，只 Record 不 SetDirty，编辑器不认为有改动；只 SetDirty 不 Record，改完撤不回去。

## 5. 核心机制三：AssetDatabase 与导入管线

`AssetDatabase` 是编辑器里操作资产的唯一正确入口（运行时不存在）：

```csharp
string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Art" });
foreach (string guid in guids)
{
    string path = AssetDatabase.GUIDToAssetPath(guid);
    // ...
}

AssetDatabase.Refresh();          // 让 Unity 重新扫描磁盘
AssetDatabase.SaveAssets();       // 把脏资产写盘
AssetDatabase.ImportAsset(path);  // 重新导入某个资产（改导入设置后必须调）
```

导入管线的钩子：

```csharp
public class ModelImportRules : AssetPostprocessor
{
    // 模型导入前：改缩放、材质生成方式
    void OnPreprocessModel()
    {
        var importer = (ModelImporter)assetImporter;
        importer.globalScale = 1f;
    }

    // 贴图导入前：改压缩、mipmap
    void OnPreprocessTexture()
    {
        var importer = (TextureImporter)assetImporter;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
    }

    // 一批资源导入完成后：做跨资产的检查
    void OnPostprocessAllAssets(string[] imported, string[] deleted,
                                string[] moved, string[] movedFrom)
    {
        // 例如：检查新导入的模型是否缺少材质
    }
}
```

关键概念：**改完 `importer` 的设置并不自动生效**，要么走 `SaveAndReimport()`，要么 `AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate)`。这是新手最常踩的坑。

## 6. 编辑器与运行时的边界

- 引用 `UnityEditor` 的代码**不能进构建**。两种隔离方式：
  - 放在名为 `Editor` 的文件夹下（Unity 的约定）；
  - 用 asmdef 把 `includePlatforms` 设为 `Editor`；
- 运行时代码里想“编辑器里才执行”的一小段，用 `#if UNITY_EDITOR`；但**不要**用它包住整个业务类，否则构建和编辑器行为会出现两套；
- 编辑器独有能力（`AssetDatabase`、`Undo`、`PrefabUtility`）在 Player 里不存在，所以“工具逻辑”和“运行时逻辑”要分层，别让运行时去依赖工具类。

## 7. 批处理与自动化构建

CI 上跑 Unity 通常是命令行 + `-executeMethod`：

```powershell
Unity.exe -quit -batchmode -projectPath "D:\unity\rpgdemo" `
  -executeMethod BuildTools.BuildWindows `
  -logFile build.log
```

```csharp
public static class BuildTools
{
    public static void BuildWindows()
    {
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = "Builds/Windows/rpgdemo.exe",
            target = BuildTarget.StandaloneWindows64,
        };
        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
```

概念要点：

- `-batchmode` 没有界面，出错只能看日志；
- `-quit` 让 Unity 在方法执行完后退出；
- 退出码要自己给（`EditorApplication.Exit(1)`），否则 CI 认为成功；
- 批处理同样会抢占工程锁，**工程被编辑器打开时不能跑**。

## 8. 常见坑（面试加分项）

- 改了字段没 `SetDirty`：Inspector 看起来变了，切场景/重启就丢；
- 用了 `SerializedProperty` 但忘了 `Update()`/`ApplyModifiedProperties()`：读到的还是旧值；
- 在 `OnInspectorGUI` 里每帧 `new SerializedObject`：Inspector 卡顿；
- 多选编辑只处理 `target`：应该遍历 `targets`；
- `AssetPostprocessor` 里改导入设置但没有重新导入：设置不生效；
- 工具脚本放在 `Assets` 根目录且引用了 `UnityEditor`：打包直接报错；
- 批量改 Prefab 时直接改实例：导致大量 Override，正确的做法是改 Prefab 资产本体（`PrefabUtility.LoadPrefabContents` + `SaveAsPrefabAsset`）；
- 工具没有幂等性：重复点两次结果翻倍（批量加组件、批量改名最容易出）。

## 9. 高频面试问答

### 你做过什么编辑器工具？

> 按“问题 → 做法 → 效果”答。例如：模型批量导入时缩放和材质设置不统一，我写了 `AssetPostprocessor`，按目录规则统一设 `globalScale` 和材质生成方式，省掉了每批模型手工点十几次；再比如一个 `EditorWindow` 扫描全工程的 Prefab，找出挂了空脚本或重复组件的，构建前跑一次。

### EditorWindow、CustomEditor、PropertyDrawer 怎么选？

> 改某个组件的面板用 `CustomEditor`；只改一个字段/类型的显示用 `PropertyDrawer`；需要一个独立窗口做跨对象、跨资产的操作（列表、扫描、批量处理）用 `EditorWindow`；只是加一个命令入口用 `MenuItem`。

### 为什么不直接改字段，要用 SerializedObject？

> 因为它同时解决撤销、多选、Prefab Override 和延迟应用四件事。直接改字段等于绕开编辑器的数据层，用户按 Ctrl+Z 回不去，多选也只改一个。

### Undo 怎么做？RecordObject 和 SetDirty 有什么区别？

> 修改前 `Undo.RecordObject` 记录旧值，修改后 `EditorUtility.SetDirty` 标记需要保存。前者负责“能撤销”，后者负责“能存盘”，缺一不可。创建和销毁对象要用 `Undo.RegisterCreatedObjectUndo` / `Undo.DestroyObjectImmediate`。

### AssetPostprocessor 能做什么？

> 在资源导入前后挂钩子：`OnPreprocessModel` 改模型导入设置，`OnPreprocessTexture` 改贴图压缩，`OnPostprocessAllAssets` 在一批资源导入完成后做跨资产检查。典型用途是统一美术规范、自动生成材质、检查命名。

### 编辑器代码怎么保证不进包？

> 放 `Editor` 文件夹，或用 asmdef 把平台限制为 Editor。更彻底的做法是把工具逻辑单独程序集，运行时程序集不引用它。

### 批处理构建怎么写？要注意什么？

> `Unity.exe -batchmode -quit -executeMethod 类.方法`，方法里用 `BuildPipeline.BuildPlayer`，失败时 `EditorApplication.Exit(1)` 给 CI 一个非零退出码。注意 batchmode 没有界面、只能看日志，而且会抢工程锁。

### 给策划/美术用的工具，你会额外注意什么？

> 防误操作（二次确认、只处理选中范围）、幂等（重复执行结果不变）、有日志和进度条、出错不中断整批、不改用户没授权的资产；必要时把批量操作做成“先预览差异再应用”。

## 10. 面试回答模板

> 编辑器工具链是 Unity 的 `UnityEditor` 扩展体系：入口有 `MenuItem`、`EditorWindow`、`CustomEditor`、`PropertyDrawer` 和 `AssetPostprocessor`，分别对应菜单命令、独立工具窗口、组件面板、字段绘制和导入管线。底层依赖 `SerializedObject` 保证撤销、多选和 Prefab Override 正确，依赖 `Undo` 和 `SetDirty` 保证可撤销、可保存，依赖 `AssetDatabase` 操作资产。工具代码必须隔离在 Editor 程序集，不能进构建。工程上最有价值的是把导入规范、资源检查、批量修改和 CI 构建自动化，让策划美术少点几十次、让构建可重复。

一句话记忆：

> 菜单、窗口、面板、字段、导入管线——五个入口；SerializedObject 管数据，Undo 管反悔，AssetDatabase 管资产，Editor 文件夹管隔离。

## 11. 和已有专题的关系

- 工程化打包（`Unity工程化打包与项目经验面试总结.md`）：批处理构建、asmdef、CI 与本篇第 7 节直接衔接；
- 架构与设计模式（`Unity架构与设计模式面试总结.md`）：工具代码同样要分层，别让运行时依赖编辑器；
- 场景与资源加载（`Unity场景与资源加载面试总结.md`）：`AssetDatabase` 与运行时加载是两套 API，面试常拿来对比；
- 反射与特性（`Unity_CSharp反射与特性.md`）：很多 Inspector 工具、序列化框架都靠反射与特性驱动。

## 参考资料

- [Unity Manual：Extending the Editor](https://docs.unity3d.com/2022.3/Documentation/Manual/ExtendingTheEditor.html)
- [Unity Scripting API：EditorWindow](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/EditorWindow.html)
- [Unity Scripting API：AssetPostprocessor](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/AssetPostprocessor.html)
- [Unity Scripting API：Undo](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Undo.html)
