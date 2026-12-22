// ============================================================
// 入口 4（下）：CustomPropertyDrawer —— 决定“这个字段怎么画”
// 放在：Assets/Editor/06_MinMaxDrawer.cs
// 依赖：05_MinMaxAttribute.cs（放 Assets/Scripts）
// 验收：带 [MinMax] 的 float 变成滑条；手动输入超范围会被夹回
// ============================================================

using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(MinMaxAttribute))]   // 登记：见到 MinMax 特性就用本类画
public class MinMaxDrawer : PropertyDrawer
{
    // position 是 Inspector 已经算好的矩形区域；property 是字段节点；label 是显示名
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        var attr = (MinMaxAttribute)attribute;   // attribute 就是特性实例，能读到 Min / Max

        if (property.propertyType == SerializedPropertyType.Float)
        {
            // 赋值才会真正改数据；EditorGUI 是 Rect 版控件（不带自动布局）
            property.floatValue = EditorGUI.Slider(
                position, label, property.floatValue, attr.Min, attr.Max);
        }
        else if (property.propertyType == SerializedPropertyType.Integer)
        {
            // 整数也要支持，否则 [MinMax] 用在 int 上会画坏
            property.intValue = EditorGUI.IntSlider(
                position, label, property.intValue,
                Mathf.RoundToInt(attr.Min), Mathf.RoundToInt(attr.Max));
        }
        else
        {
            // 其他类型兜底：按默认方式画，保证不会“字段消失”
            EditorGUI.PropertyField(position, property, label);
        }
    }

    // 控件高度：单行控件用默认高度；多行控件必须按内容计算，否则会被裁切
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUI.GetPropertyHeight(property, label, true);
    }
}
