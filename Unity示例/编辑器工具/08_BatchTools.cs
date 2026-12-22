// ============================================================
// 入口 1 + AssetDatabase：批量工具（把前面几个入口串起来）
// 放在：Assets/Editor/08_BatchTools.cs
// 验收：批量改名能一次 Ctrl+Z 撤销；重复点“加 Rigidbody”不会重复加；
//      “检查空脚本”能在 Console 里定位到具体 Prefab
// ============================================================

using UnityEditor;
using UnityEngine;

public static class BatchTools
{
    // 批量重命名：一次记录、一次撤销
    [MenuItem("Tools/编辑器示例/批量重命名选中物体")]
    static void BatchRename()
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected.Length == 0)
        {
            Debug.LogWarning("先选中一些物体");
            return;
        }

        // 开一个新的撤销组：避免和用户之前的操作（例如刚拖过的物体）落在同一组里
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("批量重命名");

        // 一次 RecordObjects 只产生“一条记录”（这条记录覆盖多个对象），
        // 撤销单位是“组”不是“记录”，所以这里不需要 CollapseUndoOperations
        Undo.RecordObjects(selected, "批量重命名");

        for (int i = 0; i < selected.Length; i++)
        {
            selected[i].name = $"Prop_{i:00}";        // 补零编号
            EditorUtility.SetDirty(selected[i]);      // 标记保存
            // 这里不需要 RecordPrefabInstancePropertyModifications：
            // 改名改的是“对象名”，不属于 Prefab 的“属性覆盖表”，实例名本身会随实例保存。
        }
    }

    // 批量加组件：必须幂等，重复点不能加出两个
    [MenuItem("Tools/编辑器示例/给选中物体加 Rigidbody")]
    static void AddRigidbody()
    {
        // 用户触发的批量操作：先开新组，避免和上一个操作混成一次撤销
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("批量加 Rigidbody");

        foreach (GameObject go in Selection.gameObjects)
        {
            if (go.GetComponent<Rigidbody>() != null)
                continue;                    // 已经有就跳过（幂等）

            Undo.AddComponent<Rigidbody>(go);   // 用 Undo 版本，用户能撤销
            EditorUtility.SetDirty(go);
            // 这里也不需要 RecordPrefabInstancePropertyModifications：
            // 增删组件属于“结构变更”（added components），由 Undo.AddComponent 登记，
            // 不走属性覆盖表；那个 API 只处理“属性值被改”的情况。
        }
    }

    // 全工程扫描：找出挂了空脚本（Missing Script）的 Prefab
    [MenuItem("Tools/编辑器示例/检查 Prefab 空脚本")]
    static void CheckMissingScripts()
    {
        // 纯只读操作：不产生撤销记录，所以不需要 IncrementCurrentGroup
        // t: 是类型过滤；也可以 l:Label，或把第二个参数换成具体目录
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });

        int broken = 0;
        int index = 0;

        try
        {
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);   // GUID → 路径
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                // 每 20 个刷一次进度条，避免频繁重绘
                if (index++ % 20 == 0)
                {
                    EditorUtility.DisplayProgressBar(
                        "检查空脚本", path, (float)index / Mathf.Max(1, guids.Length));
                }

                // 空脚本在组件数组里会表现为 null 元素
                foreach (Component c in prefab.GetComponentsInChildren<Component>(true))
                {
                    if (c != null) continue;

                    Debug.LogWarning($"发现空脚本：{path}", prefab);   // context 便于定位
                    broken++;
                    break;   // 一个 Prefab 只报一次
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();   // 无论是否异常都要清理
        }

        Debug.Log($"扫描 {guids.Length} 个 Prefab，{broken} 个存在空脚本");
    }

    // 批量把选中物体的 Transform 重置（演示：多对象 + 一次撤销）
    [MenuItem("Tools/编辑器示例/重置选中物体 Transform")]
    static void ResetTransforms()
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected.Length == 0) return;

        Undo.IncrementCurrentGroup();            // 与其他操作隔离
        Undo.SetCurrentGroupName("重置 Transform");
        Undo.RecordObjects(selected, "重置 Transform");

        foreach (GameObject go in selected)
        {
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            EditorUtility.SetDirty(go);

            // 改的是 Transform 的属性值 → 属于“属性修改”，对 Prefab 实例要登记覆盖
            PrefabUtility.RecordPrefabInstancePropertyModifications(go);
        }
    }
}
