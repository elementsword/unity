using UnityEngine;

/// <summary>
/// 不使用 PolygonCollider2D，手动判断点击点是否位于多边形内部。
/// 示例以常见的2D正交相机和XY平面为基础。
/// </summary>
public class PointInPolygonExample : MonoBehaviour
{
    [SerializeField]
    private Camera targetCamera;

    // 多边形顶点，使用当前GameObject的局部坐标。
    // 顶点可以顺时针或逆时针排列，但不要组成自相交多边形。
    [SerializeField]
    private Vector2[] localVertices =
    {
        new Vector2(-2f, -1f),
        new Vector2(0f, 2f),
        new Vector2(2f, -1f)
    };

    private void Awake()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;
    }

    private void Update()
    {
        if (!Input.GetMouseButtonDown(0))
            return;

        if (targetCamera == null)
            return;

        // 鼠标屏幕坐标转换成世界坐标。
        Vector3 worldPoint =
            targetCamera.ScreenToWorldPoint(
                Input.mousePosition
            );

        // 顶点使用局部坐标，因此点击点也要转换到当前物体的局部坐标。
        Vector3 localPoint3D =
            transform.InverseTransformPoint(worldPoint);

        Vector2 localPoint = new Vector2(
            localPoint3D.x,
            localPoint3D.y
        );

        bool isInside = IsPointInPolygon(
            localPoint,
            localVertices
        );

        Debug.Log(
            isInside
                ? "点击在多边形内部或边界上"
                : "点击在多边形外部"
        );
    }

    /// <summary>
    /// 使用射线奇偶规则判断点是否位于简单多边形内。
    /// 点位于边界上时也返回true。
    /// </summary>
    public static bool IsPointInPolygon(
        Vector2 point,
        Vector2[] vertices)
    {
        if (vertices == null || vertices.Length < 3)
            return false;

        bool isInside = false;
        int previousIndex = vertices.Length - 1;

        for (int currentIndex = 0;
             currentIndex < vertices.Length;
             currentIndex++)
        {
            Vector2 start = vertices[previousIndex];
            Vector2 end = vertices[currentIndex];

            // 点击点恰好位于多边形边上时，直接认为命中。
            if (IsPointOnSegment(point, start, end))
                return true;

            // 只有边的两个端点分别位于点击点水平线的上下两侧时，
            // 这条边才可能与向右射线相交。
            bool crossesHorizontalLine =
                (start.y > point.y)
                != (end.y > point.y);

            if (crossesHorizontalLine)
            {
                // 计算这条边与“经过点击点的水平线”的交点X坐标。
                float intersectionX =
                    start.x
                    + (point.y - start.y)
                    * (end.x - start.x)
                    / (end.y - start.y);

                // 交点位于点击点右侧，说明向右射线穿过一次边界。
                // 每穿过一次就在内部和外部之间切换。
                if (point.x < intersectionX)
                    isInside = !isInside;
            }

            previousIndex = currentIndex;
        }

        return isInside;
    }

    /// <summary>
    /// 判断点是否位于线段上，处理点击边界的情况。
    /// </summary>
    private static bool IsPointOnSegment(
        Vector2 point,
        Vector2 start,
        Vector2 end)
    {
        const float epsilon = 0.0001f;

        Vector2 segment = end - start;
        Vector2 startToPoint = point - start;

        // 二维叉积接近0，表示点与线段所在直线共线。
        float cross =
            segment.x * startToPoint.y
            - segment.y * startToPoint.x;

        if (Mathf.Abs(cross) > epsilon)
            return false;

        // 点积小于0，表示点在线段起点外侧。
        float dot = Vector2.Dot(
            startToPoint,
            segment
        );

        if (dot < -epsilon)
            return false;

        // 点积超过线段长度平方，表示点在线段终点外侧。
        if (dot > segment.sqrMagnitude + epsilon)
            return false;

        return true;
    }

    private void OnDrawGizmosSelected()
    {
        if (localVertices == null || localVertices.Length < 2)
            return;

        Gizmos.color = Color.yellow;

        for (int i = 0; i < localVertices.Length; i++)
        {
            int nextIndex = (i + 1) % localVertices.Length;

            Vector3 start = transform.TransformPoint(
                localVertices[i]
            );

            Vector3 end = transform.TransformPoint(
                localVertices[nextIndex]
            );

            Gizmos.DrawLine(start, end);
        }
    }
}
