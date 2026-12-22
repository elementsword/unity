// ============================================================
// 入口 4（上）：PropertyAttribute —— 只负责“携带参数”
// 放在：Assets/Scripts/05_MinMaxAttribute.cs
// 说明：特性本身不画任何东西；真正画界面的是 06_MinMaxDrawer.cs
// ============================================================

using UnityEngine;   // PropertyAttribute 在 UnityEngine 里

// 继承 PropertyAttribute 才能当特性用（[MinMax(0, 100)] 这种写法）
public class MinMaxAttribute : PropertyAttribute
{
    public readonly float Min;   // 允许的最小值，构造时传入
    public readonly float Max;   // 允许的最大值

    public MinMaxAttribute(float min, float max)
    {
        Min = min;
        Max = max;
    }
}

// 用法：写在任意 MonoBehaviour 的序列化字段上
//
//     [MinMax(0f, 100f)]
//     public float fireRate = 10f;
//
// 如果没有对应的 Drawer，这个特性不会改变任何显示效果（只是元数据）。
