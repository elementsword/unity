// ============================================================
// 入口 2：EditorWindow —— 给编辑器加一块独立面板
// 放在：Assets/Editor/02_EditorWindowDemo.cs
// 验收：菜单 Tools > 编辑器示例 > 打开创建窗口
//      拖到 50 → 点创建 → 按【一次】Ctrl+Z，50 个物体一起消失
// ============================================================

using UnityEditor;   // EditorWindow、Undo、EditorUtility、SceneView
using UnityEngine;   // GameObject、Vector3、Random

public class EditorWindowDemo : EditorWindow
{
    // 窗口状态：只活在这个窗口实例里；关窗即丢，所以用 EditorPrefs 持久化
    const string CountKey = "Demo.CreateCount";
    const int MinCount = 1;
    const int MaxCount = 200;

    int _count = 10;
    Vector2 _scroll;

    [MenuItem("Tools/编辑器示例/打开创建窗口")]
    static void Open()
    {
        // 有就聚焦、没有才创建；标题只在首次创建时生效
        GetWindow<EditorWindowDemo>("创建演示");
    }

    // 窗口创建、脚本重编译后重建时都会调用
    void OnEnable()
    {
        // 从编辑器偏好里恢复上次的数量；外部数据一律夹取到合法范围
        _count = Mathf.Clamp(EditorPrefs.GetInt(CountKey, _count), MinCount, MaxCount);
    }

    // 窗口关闭、重编译前调用
    void OnDisable()
    {
        EditorPrefs.SetInt(CountKey, _count);
    }

    // 一帧里会被调用多次（Layout、Repaint、各种输入事件），只画界面、不做重活
    void OnGUI()
    {
        GUILayout.Label("批量创建测试物体", EditorStyles.boldLabel);

        // 滑条：用 _count 当前值决定位置，返回新值；控件本身不存值，必须赋值回来
        _count = EditorGUILayout.IntSlider("数量", _count, MinCount, MaxCount);

        // 动态创建物体数量大时，用 ScrollView 承载列表
        _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.Height(60));
        GUILayout.Label($"将创建 {_count} 个空物体");
        EditorGUILayout.EndScrollView();

        using (new EditorGUILayout.HorizontalScope())   // 横排布局
        {
            if (GUILayout.Button("创建"))
                CreateObjects();

            if (GUILayout.Button("清空演示物体"))
                ClearObjects();
        }

        // 按钮之外的地方不做副作用：OnGUI 一帧会跑多次，裸写会重复执行
        EditorGUILayout.HelpBox(
            "创建后按一次 Ctrl+Z 可以整批撤销（Undo 分组 + 合并）。", MessageType.Info);
    }

    void CreateObjects()
    {
        // 开一个新的撤销分组，并命名，Edit 菜单里会显示成 "Undo 批量创建"
        Undo.SetCurrentGroupName("批量创建");
        int group = Undo.GetCurrentGroup();   // 记下锚点，最后用它合并

        try
        {
            for (int i = 0; i < _count; i++)
            {
                // 进度条要放在 try 里，finally 里清理，异常时也不会残留
                EditorUtility.DisplayProgressBar("创建中", $"{i + 1}/{_count}", (i + 1f) / _count);

                var go = new GameObject($"Demo_{i:00}");   // 00/01/02… 补零命名
                go.transform.position = new Vector3(i % 10, 0, i / 10);
                Undo.RegisterCreatedObjectUndo(go, "批量创建");  // 不登记，Ctrl+Z 删不掉
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        Undo.CollapseUndoOperations(group);   // 把本组的多条记录合并成一条
        SceneView.RepaintAll();               // 让 Scene 视图立刻刷新
    }

    void ClearObjects()
    {
        // 用 Undo 版本销毁，用户还能反悔
        foreach (GameObject go in FindObjectsOfType<GameObject>())
        {
            if (go.name.StartsWith("Demo_"))
                Undo.DestroyObjectImmediate(go);
        }
    }
}
