// ============================================================
// 入口 1：MenuItem —— 给编辑器加一条菜单命令
// 放在：Assets/Editor/01_MenuItemDemo.cs
// 验收：顶部菜单 Tools > 编辑器示例 > 打印选中物体
// ============================================================

using UnityEditor;   // Selection、MenuItem、Undo、EditorUtility 都在这里
using UnityEngine;   // GameObject、Debug

public static class MenuItemDemo
{
    // 路径里的 "/" 会自动分级成子菜单：Tools > 编辑器示例 > 打印选中物体
    // 方法必须是 static：编辑器扫描程序集时没有实例可调用
    [MenuItem("Tools/编辑器示例/打印选中物体")]
    static void LogSelection()
    {
        GameObject[] selected = Selection.gameObjects;   // Hierarchy 里选中的物体（在 Project 里选资产时为空）
        if (selected.Length == 0)
        {
            Debug.LogWarning("没有选中物体");             // 空选择时给提示，比静默无反应好
            return;
        }

        foreach (GameObject go in selected)
        {
            // 第二个参数是 context：点 Console 里的日志时，会在 Hierarchy 高亮这个物体
            Debug.Log($"{go.name} 位置={go.transform.position}", go);
        }
    }

    // 同路径 + true 的重载 = 校验函数；返回 false 时菜单项变灰不可点
    [MenuItem("Tools/编辑器示例/打印选中物体", true)]
    static bool LogSelectionValidate()
    {
        return Selection.gameObjects.Length > 0;
    }

    // 第三个参数 priority 控制排序：数字小的在上；两项相差大于 10 时 Unity 会自动画分隔线
    [MenuItem("Tools/编辑器示例/批量去空格", false, 100)]
    static void TrimNames()
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected.Length == 0) return;

        // 改之前先记录，否则用户按 Ctrl+Z 撤不回来
        Undo.RecordObjects(selected, "去掉名字首尾空格");

        foreach (GameObject go in selected)
        {
            go.name = go.name.Trim();          // 真正的修改
            EditorUtility.SetDirty(go);        // 标记需要保存
        }
    }

    // 也可以把菜单挂到别的菜单树：GameObject 右键菜单
    [MenuItem("GameObject/编辑器示例/在原点创建一个标记", false, 20)]
    static void CreateMarker()
    {
        var go = new GameObject("Marker");               // 创建到当前活动场景
        Undo.RegisterCreatedObjectUndo(go, "创建标记");    // 登记“创建”，否则 Ctrl+Z 删不掉

        Undo.RecordObject(go.transform, "移动标记");       // 先记录，再修改（顺序不能反）
        go.transform.position = Vector3.zero;             // 默认就是 0，这里示范“创建后改属性也要单独记录”
    }
}
