// ============================================================
// 运行时组件：被 SpawnPointEditor 编辑的数据
// 放在：Assets/Scripts/03_SpawnPoint.cs   （注意：不是 Editor 文件夹！）
// 依赖：05_MinMaxAttribute.cs（同目录，提供 [MinMax] 特性）
// 作用：提供 size / weight / radius / prefab 四个可序列化字段 + 一个改自己的方法
// ============================================================

using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    [Tooltip("生成区域尺寸")]              // Inspector 悬停提示（由 Unity 读取，不影响运行）
    public Vector3 size = Vector3.one;    // public 字段才会被序列化并显示

    [Range(0f, 10f)]                      // 画成 0~10 的滑条；只限制输入，不限制代码赋值
    public float weight = 1f;

    [MinMax(0f, 100f)]                    // 自定义特性（依赖 05），由 06_MinMaxDrawer 画成滑条
    public float radius = 5f;             // 生成半径，04 的 OnSceneGUI 会在 Scene 里画出这个圆

    public GameObject prefab;             // 要生成的预制体引用，可以为空

    // 供编辑器面板按钮调用的普通方法：
    // 注意它直接改 transform，不经过 SerializedObject，所以调用方要自己补 Undo 与 SetDirty
    public void RandomScale()
    {
        transform.localScale = Vector3.one * Random.Range(0.5f, 1.5f);
    }
}
