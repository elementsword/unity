using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

/// <summary>
/// 自定义圆形技能 CD。
///
/// 保留原案例的实现方式：
/// 1. 一个圆心；
/// 2. 一圈圆周顶点；
/// 3. 所有三角形共用同一个圆心；
/// 4. 根据 percent 修改圆周顶点颜色。
///
/// percent：0 表示没有灰色覆盖，1 表示全部灰色覆盖。
/// </summary>
[AddComponentMenu("UI/Circle Cooldown Image")]
public class CircleCooldownImage : Image
{
    [SerializeField, Range(0f, 1f)]
    private float progress;

    [SerializeField, Min(3)]
    private int segments = 100;

    [SerializeField]
    private Color cooldownColor =
        new Color32(90, 90, 90, 255);

    /// <summary>
    /// 保留原 Lua 中 image.percent 的使用方式。
    /// 设置数值后自动通知 Unity 重新生成顶点。
    /// </summary>
    public float percent
    {
        get => progress;
        set
        {
            float newValue = Mathf.Clamp01(value);

            if (Mathf.Approximately(progress, newValue))
                return;

            progress = newValue;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper toFill)
    {
        // 清除 Image 默认生成的矩形网格。
        toFill.Clear();

        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 0f || rect.height <= 0f)
            return;

        int validSegments = Mathf.Max(3, segments);
        Vector2 center = rect.center;

        // 使用宽高中较小的值，防止非正方形 Rect 中的圆形越界。
        float radius =
            Mathf.Min(rect.width, rect.height) * 0.5f;

        Sprite activeSprite = overrideSprite;

        // Sprite 位于图集时，OuterUV 是它在整张图集中的实际区域。
        Vector4 outerUv = activeSprite != null
            ? DataUtility.GetOuterUV(activeSprite)
            : new Vector4(0f, 0f, 1f, 1f);

        float uvWidth = outerUv.z - outerUv.x;
        float uvHeight = outerUv.w - outerUv.y;

        Vector2 uvCenter = new Vector2(
            outerUv.x + uvWidth * 0.5f,
            outerUv.y + uvHeight * 0.5f
        );

        Color grayColor =
            MultiplyColor(color, cooldownColor);

        // percent大于0时，圆心固定使用灰色。
        // percent等于0时使用原色，表示没有CD覆盖。
        Color centerColor = progress > 0f
            ? grayColor
            : color;

        // 0号顶点：整个圆只添加这一个圆心。
        AddVertex(
            toFill,
            center,
            uvCenter,
            centerColor
        );

        // 根据percent计算需要变成灰色的完整扇形数量。
        int coveredSegments = Mathf.RoundToInt(
            progress * validSegments
        );

        float radiansPerSegment =
            2f * Mathf.PI / validSegments;

        // 添加圆周顶点。
        // 最后多添加一个与第一个圆周点重合的顶点，用于封闭圆形。
        for (int i = 0; i <= validSegments; i++)
        {
            // 从顶部开始，沿顺时针方向生成圆周点。
            float angle =
                Mathf.PI * 0.5f
                - i * radiansPerSegment;

            Vector2 direction = new Vector2(
                Mathf.Cos(angle),
                Mathf.Sin(angle)
            );

            Vector2 position =
                center + direction * radius;

            Vector2 uv = uvCenter + new Vector2(
                direction.x * uvWidth * 0.5f,
                direction.y * uvHeight * 0.5f
            );

            // K个完整灰色扇形需要K+1个灰色圆周点。
            // coveredSegments为0时不设置任何灰色圆周点。
            bool isCovered =
                coveredSegments > 0
                && i <= coveredSegments;

            Color vertexColor = isCovered
                ? grayColor
                : color;

            // 循环中只添加圆周顶点，不再重复添加圆心。
            AddVertex(
                toFill,
                position,
                uv,
                vertexColor
            );
        }

        // 顶点编号：
        // 0 = 唯一的圆心；
        // 1 = 第一个圆周点；
        // 2 = 第二个圆周点；
        // ...
        // 每个三角形都共用0号圆心顶点。
        for (int i = 0; i < validSegments; i++)
        {
            int currentEdge = i + 1;
            int nextEdge = i + 2;

            // 圆周点按顺时针生成，因此使用“圆心、下一点、当前点”。
            toFill.AddTriangle(
                0,
                nextEdge,
                currentEdge
            );
        }
    }

    private static void AddVertex(
        VertexHelper vertexHelper,
        Vector2 position,
        Vector2 uv,
        Color vertexColor)
    {
        UIVertex vertex = UIVertex.simpleVert;
        vertex.position = position;
        vertex.uv0 = uv;
        vertex.color = vertexColor;
        vertexHelper.AddVert(vertex);
    }

    private static Color MultiplyColor(
        Color first,
        Color second)
    {
        return new Color(
            first.r * second.r,
            first.g * second.g,
            first.b * second.b,
            first.a * second.a
        );
    }

    /// <summary>
    /// 让点击范围与圆形一致，避免四个透明角也接收点击。
    /// </summary>
    public override bool IsRaycastLocationValid(
        Vector2 screenPoint,
        Camera eventCamera)
    {
        if (!base.IsRaycastLocationValid(
                screenPoint,
                eventCamera))
        {
            return false;
        }

        if (!RectTransformUtility
                .ScreenPointToLocalPointInRectangle(
                    rectTransform,
                    screenPoint,
                    eventCamera,
                    out Vector2 localPoint))
        {
            return false;
        }

        Rect rect = rectTransform.rect;
        float radius =
            Mathf.Min(rect.width, rect.height) * 0.5f;

        return (localPoint - rect.center).sqrMagnitude
            <= radius * radius;
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        progress = Mathf.Clamp01(progress);
        segments = Mathf.Max(3, segments);
        SetVerticesDirty();
    }
#endif
}
