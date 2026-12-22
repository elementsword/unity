using UnityEngine;
using UnityEngine.Sprites; // DataUtility.GetOuterUV
using UnityEngine.UI;      // Image、VertexHelper、UIVertex

/// <summary>
/// 圆形 UI 图片。
///
/// 继承 Image，因此仍然具有 sprite、color、material、raycastTarget 等属性；
/// 这里只重写 Image 生成网格的方式，把默认矩形改成三角扇圆形。
/// </summary>
public class CircleImage : Image
{
    // 圆周被切成多少段。
    // 3 是三角形；段数越大越接近圆，但顶点和三角形越多。
    [SerializeField, Min(3)]
    private int segments = 50;

    /// <summary>
    /// Unity 在 UI 几何需要重建时调用，不是每帧固定调用。
    /// VertexHelper 用于写入顶点和三角形索引。
    /// </summary>
    protected override void OnPopulateMesh(VertexHelper toFill)
    {
        // 清除 Image 原本准备生成的矩形顶点。
        toFill.Clear();

        // 防止运行时代码把 segments 设置成小于3，导致无法组成有效封闭图形。
        int validSegments = Mathf.Max(3, segments);

        // GetPixelAdjustedRect 会考虑当前 Canvas 的像素调整，
        // rect.x/y 不一定以0为中心，所以后面使用 rect.center，而不是假定圆心是Vector3.zero。
        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 0f || rect.height <= 0f)
            return;

        // 使用宽高中的较小值作为直径，保证非正方形RectTransform中也能完整容纳圆。
        float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
        Vector2 positionCenter = rect.center;

        // overrideSprite 会优先返回外部覆盖Sprite；没有覆盖时会返回普通sprite。
        Sprite activeSprite = overrideSprite;

        // UV格式：(minX, minY, maxX, maxY)。
        // Sprite位于Atlas时，UV通常只占整张Atlas中的一小块区域。
        // 没有Sprite时使用0~1，配合Image默认白色纹理生成纯色圆。
        Vector4 uv = activeSprite != null
            ? DataUtility.GetOuterUV(activeSprite)
            : new Vector4(0f, 0f, 1f, 1f);

        float uvWidth = uv.z - uv.x;
        float uvHeight = uv.w - uv.y;

        // 原文写成 (uvWidth + uv.x) / 2，这是错误的：
        // 如果Atlas区域不是从0开始，它算出来的就不是min和max的中点。
        // 正确公式是 min + width / 2，也就是 (min + max) / 2。
        Vector2 uvCenter = new Vector2(
            uv.x + uvWidth * 0.5f,
            uv.y + uvHeight * 0.5f
        );

        // UIVertex.simpleVert 会初始化UI常用的默认法线、切线和颜色等数据，
        // 比直接 new UIVertex() 更适合作为模板。
        UIVertex vertex = UIVertex.simpleVert;

        // 添加0号顶点：圆心。
        vertex.position = positionCenter;
        vertex.color = color;
        vertex.uv0 = uvCenter;
        toFill.AddVert(vertex);

        // 相邻两个圆周顶点之间相差的弧度。
        float radiansPerSegment = 2f * Mathf.PI / validSegments;

        // 添加圆周顶点。
        // 使用 <= 会额外生成最后一个顶点，它和第一个圆周顶点位置相同，
        // 这样最后一个三角形可以自然封口。
        for (int i = 0; i <= validSegments; i++)
        {
            float radians = i * radiansPerSegment;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);

            // 圆周顶点在当前RectTransform局部坐标中的位置。
            vertex.position = positionCenter + new Vector2(
                cos * radius,
                sin * radius
            );

            vertex.color = color;

            // 把单位圆方向映射到Sprite所在的UV区域。
            // 圆心对应UV中心，左右边界对应minX/maxX，上下边界对应minY/maxY。
            vertex.uv0 = uvCenter + new Vector2(
                cos * uvWidth * 0.5f,
                sin * uvHeight * 0.5f
            );

            toFill.AddVert(vertex);
        }

        // 顶点编号：
        // 0             = 圆心
        // 1             = 第一个圆周点
        // 2             = 第二个圆周点
        // ...
        // validSegments+1 = 与第一个圆周点重合的封口点
        //
        // 每个扇形三角形都由“圆心 + 当前圆周点 + 下一个圆周点”组成。
        for (int i = 0; i < validSegments; i++)
        {
            toFill.AddTriangle(
                0,
                i + 1,
                i + 2
            );
        }
    }

    /// <summary>
    /// Image默认按整个RectTransform矩形判断点击，和生成的圆形Mesh无关。
    /// 如果不重写这个方法，圆形四角的透明区域仍可能接收点击。
    /// </summary>
    public override bool IsRaycastLocationValid(
        Vector2 screenPoint,
        Camera eventCamera)
    {
        // 保留Image原有的射线有效性判断，例如alphaHitTestMinimumThreshold。
        if (!base.IsRaycastLocationValid(screenPoint, eventCamera))
            return false;

        // 把屏幕坐标转换为当前RectTransform的局部坐标。
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform,
                screenPoint,
                eventCamera,
                out Vector2 localPoint))
        {
            return false;
        }

        Rect rect = rectTransform.rect;
        Vector2 center = rect.center;
        float radius = Mathf.Min(rect.width, rect.height) * 0.5f;

        // 点到圆心的距离平方 <= 半径平方，才算真正点在圆内。
        // 使用平方距离可以避免不必要的开平方运算。
        return (localPoint - center).sqrMagnitude
            <= radius * radius;
    }

#if UNITY_EDITOR
    // Inspector中修改segments时，让Unity重新生成UI网格。
    protected override void OnValidate()
    {
        base.OnValidate();
        segments = Mathf.Max(3, segments);
        SetVerticesDirty();
    }
#endif
}
