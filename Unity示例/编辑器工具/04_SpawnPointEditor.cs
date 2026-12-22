// ============================================================
// 入口 3：CustomEditor —— 替换 SpawnPoint 的 Inspector 面板
// 放在：Assets/Editor/04_SpawnPointEditor.cs
// 依赖：03_SpawnPoint.cs（放 Assets/Scripts）
// 验收：改字段能 Ctrl+Z；多选两个点按钮都变；Prefab 实例出现 Override 蓝线
// ============================================================

using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SpawnPoint))]   // 登记：SpawnPoint 由本类画面板
[CanEditMultipleObjects]             // 允许多选编辑；没有它，多选时面板提示“不支持”
public class SpawnPointEditor : Editor
{
    public override void OnInspectorGUI()   // 重绘回调：选中变化、改值、Undo、滚动时都会调
    {
        serializedObject.Update();          // ① 读：把对象当前值同步进副本

        // 按“序列化字段名”查找（不是属性名）；找不到返回 null
        SerializedProperty size = serializedObject.FindProperty("size");
        SerializedProperty weight = serializedObject.FindProperty("weight");
        SerializedProperty radius = serializedObject.FindProperty("radius");
        SerializedProperty prefab = serializedObject.FindProperty("prefab");

        // 画字段：自带撤销、多选混合值、Prefab Override、[Range]/[MinMax] 等特性
        EditorGUILayout.PropertyField(size);
        EditorGUILayout.PropertyField(weight);
        EditorGUILayout.PropertyField(radius);
        EditorGUILayout.PropertyField(prefab);

        // ② 写：先提交，保证下面按钮里的 sp.size / sp.radius 是用户刚改完的值
        serializedObject.ApplyModifiedProperties();

        EditorGUILayout.Space(6);

        if (GUILayout.Button("随机缩放（可撤销）"))
            RandomizeSelected();

        if (GUILayout.Button("重置缩放到 1"))
            ResetScale();

        // 显示当前选中数量，验证多选是否真的生效
        EditorGUILayout.HelpBox($"当前选中 {targets.Length} 个 SpawnPoint", MessageType.None);
    }

    void RandomizeSelected()
    {
        if (targets.Length == 0) return;

        // 开新撤销组并命名，最后合并成一条
        Undo.SetCurrentGroupName("随机缩放");
        int group = Undo.GetCurrentGroup();

        // 被修改的是 Transform，所以记录 Transform；批量一次记完
        Undo.RecordObjects(GetSelectedTransforms(), "随机缩放");

        foreach (Object obj in targets)          // targets = 全部选中对象
            ((SpawnPoint)obj).RandomScale();     // 直接改对象，绕过 SerializedObject

        foreach (Object obj in targets)
        {
            EditorUtility.SetDirty(obj);                                     // 标记需要保存
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);    // 记成 Prefab Override
        }

        Undo.CollapseUndoOperations(group);   // 多条记录合并为一次 Ctrl+Z
        SceneView.RepaintAll();               // 让 Scene 视图立刻刷新
    }

    void ResetScale()
    {
        Transform[] transforms = GetSelectedTransforms();
        Undo.RecordObjects(transforms, "重置缩放");

        foreach (Transform t in transforms)
            t.localScale = Vector3.one;

        foreach (Object obj in targets)
        {
            EditorUtility.SetDirty(obj);                                      // 标记需要保存
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);     // 直接改 Transform，也要记成 Prefab Override
        }
    }

    // 小助手：Object[] → Transform[]，供 Undo.RecordObjects 使用
    Transform[] GetSelectedTransforms()
    {
        var list = new System.Collections.Generic.List<Transform>(targets.Length);
        foreach (Object obj in targets)
            list.Add(((SpawnPoint)obj).transform);
        return list.ToArray();
    }

    // Editor 的消息方法（不是 override）：在 Scene 视图里画辅助图形
    void OnSceneGUI()
    {
        var sp = target as SpawnPoint;
        if (sp == null) return;

        Handles.color = new Color(1f, 0.8f, 0.2f, 0.7f);
        Handles.DrawWireCube(sp.transform.position, sp.size);                 // 画出 size 范围

        Handles.color = Color.cyan;
        Handles.DrawWireDisc(sp.transform.position, Vector3.up, sp.radius);   // 画出 radius 圆
    }
}
