// 原文没有使用UnityEditor中的任何类型。
// Runtime脚本不应该随意using UnityEditor，否则构建Player时可能出错，应删除。
using UnityEditor;

using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

/// <summary>
/// 技能CD圆形图片。
/// 继承Image，并通过重写OnPopulateMesh自己生成圆形三角扇。
///
/// 注意：如果项目中同时保留案例2的CircleImage类，两个同名类会编译冲突；
/// 教程实际是在继续修改同一个CircleImage，而不是新增第二个同名类。
/// </summary>
public class CircleImage : Image
{
    /// <summary>
    /// CD进度，教程约定范围为0~1。
    ///
    /// public字段本身就会被Unity序列化，[SerializeField]在这里是重复的。
    /// 原代码也没有Clamp，因此外部可以把percent设置成小于0或大于1。
    /// </summary>
    [SerializeField]
    public float percent = 1;

    /// <summary>
    /// 当Image顶点被标记为Dirty后，Canvas重建时会调用这个方法。
    /// </summary>
    protected override void OnPopulateMesh(VertexHelper toFill)
    {
        // 清除Image默认生成的4个矩形顶点和2个三角形。
        toFill.Clear();

        // 计算当前Sprite所在UV区域的中心。
        // 注意：原文getUvCenter没有加OuterUV的min值，Sprite位于Atlas时会算错。
        Vector2 uvCenter = getUvCenter();

        // 把UI局部坐标长度转换成UV长度的比例。
        Vector2 convertVect = getConvertVect();

        // 根据percent添加圆心、圆周顶点和三角形。
        addVertex(toFill, uvCenter, convertVect);
    }

    private void addVertex(
        VertexHelper toFill,
        Vector2 uvCenter,
        Vector2 convertVect)
    {
        // 创建圆心顶点。
        // 更稳妥的写法是使用UIVertex.simpleVert，它包含UI默认法线和切线。
        UIVertex cirleCenter = new UIVertex();

        // percent完成时圆心使用Image原色。
        cirleCenter.color = color;

        if (percent < 1)
        {
            // CD未完成时，把圆心设置为深灰色。
            // 90/255f约等于0.353。
            cirleCenter.color = new Color(
                90 / 255f,
                90 / 255f,
                90 / 255f
            );
        }

        // 原文试图根据Pivot计算圆心，但这里的0.5和pivot都是比例值，
        // 顶点position却是UI局部长度单位。
        // Pivot不是(0.5,0.5)时，这个公式缺少乘以rect宽高，位置会错误。
        // 正确且简单的写法通常是rectTransform.rect.center。
        cirleCenter.position =
            new Vector2(0.5f, 0.5f)
            - rectTransform.pivot;

        // 圆心采样Sprite的UV中心。
        cirleCenter.uv0 = uvCenter;

        // 0号顶点是圆心。
        toFill.AddVert(cirleCenter);

        // 问题：网格生成函数不应该强制重置RectTransform缩放。
        // 这会覆盖用户在Inspector或动画中设置的localScale，应删除。
        rectTransform.localScale = new Vector3(1, 1, 1);

        // 把圆分成100份：最终约有102个顶点、100个三角形。
        int bran = 100;

        // percent对应多少个圆周分段。
        // 例如percent=0.5时，inParceBran=50。
        int inParceBran = (int)(bran * Mathf.Min(percent, 1));

        // 每一段的弧度；完整圆为2π。
        float radian = (2 * Mathf.PI) / bran;

        // 原文只使用width计算半径。
        // 如果RectTransform不是正方形，圆可能超出高度范围；通常应取Min(width,height)/2。
        float radius = rectTransform.rect.width / 2;

        // 从0弧度开始，也就是从圆的右侧（3点钟方向）开始。
        // 常见技能CD想从顶部开始，可以使用-Mathf.PI/2。
        float curRadian = 0;

        // 添加101个圆周点；最后一个点与第一个点重合，用于封口。
        for (int i = 0; i < bran + 1; i++)
        {
            // 当前圆周点相对于圆心的X偏移。
            float x = Mathf.Cos(curRadian) * radius;

            // 加上圆心X，得到局部坐标。
            float realX = x + cirleCenter.position.x;

            // 当前圆周点的Y偏移已经加了一次圆心Y。
            float y = Mathf.Sin(curRadian) * radius
                + cirleCenter.position.y;

            // 问题：这里又加了一次圆心Y，因此Pivot不在中心时会重复偏移。
            float realY = y + cirleCenter.position.y;

            // readPos后面完全没有使用，而且又重复添加圆心坐标，可以删除。
            Vector2 readPos = new Vector2(
                realX + cirleCenter.position.x,
                realY + cirleCenter.position.y
            );

            // 进入下一段弧度。
            curRadian += radian;

            // 创建圆周顶点；建议使用UIVertex.simpleVert。
            UIVertex vertex = new UIVertex();

            // 设置圆周点局部坐标。
            vertex.position = new Vector2(realX, realY);

            if (i >= inParceBran)
            {
                // 下标在进度分段之后，使用Image原色。
                vertex.color = color;
            }
            else
            {
                // 下标位于进度分段之前，使用灰色。
                vertex.color = new Color(
                    90 / 255f,
                    90 / 255f,
                    90 / 255f
                );
            }

            // 把局部坐标偏移转换成Sprite UV偏移，再加UV中心。
            // 注意：这里的y已经包含圆心偏移，不再是纯粹的半径偏移，
            // Pivot不在中心时会进一步导致UV错误。
            vertex.uv0 = new Vector2(x, y)
                * convertVect
                + uvCenter;

            toFill.AddVert(vertex);
        }

        // 添加三角形索引。
        // 每个三角形由：当前圆周点、圆心、下一个圆周点组成。
        int index = 1;
        for (int i = 0; i < bran; i++)
        {
            toFill.AddTriangle(index, 0, index + 1);
            index++;
        }

        // 颜色是顶点属性，会在三角形内部插值。
        // 圆心在percent<1时始终为灰色，而部分外圈顶点是原色，
        // 所以这些扇形会出现从中心灰色到外圈原色的渐变，
        // 并不是严格的“整块原色/整块灰色”扇区。
    }

    /// <summary>
    /// 取得Sprite在原纹理/Atlas中占用的UV宽高。
    /// </summary>
    private Vector2 getUvWidAndHei()
    {
        // OuterUV格式为(minX,minY,maxX,maxY)。
        Vector4 uv = Vector4.zero;

        // overrideSprite读取时：有覆盖Sprite就返回覆盖Sprite，否则返回普通sprite。
        if (overrideSprite != null)
        {
            uv = DataUtility.GetOuterUV(overrideSprite);
        }

        float uvWid = uv.z - uv.x;
        float uvHei = uv.w - uv.y;

        // 问题：这里只返回宽高，丢失了uv.x和uv.y两个最小坐标，
        // 导致后面的getUvCenter无法计算Atlas中的真实中心。
        return new Vector2(uvWid, uvHei);
    }

    /// <summary>
    /// 得到UV中心。
    /// </summary>
    private Vector2 getUvCenter()
    {
        Vector2 uvWH = getUvWidAndHei();

        // 这两个变量完全没有使用，可以删除。
        float wid = rectTransform.rect.width;
        float hei = rectTransform.rect.height;

        // 问题：这里只得到“UV区域宽高的一半”，没有加UV最小坐标。
        // 只有Sprite占据(0,0)开始的纹理区域时才可能正确。
        // Atlas中的正确公式应为：
        // new Vector2(uv.x + uvWidth/2, uv.y + uvHeight/2)
        return new Vector2(uvWH.x / 2, uvWH.y / 2);
    }

    /// <summary>
    /// 取得“每个UI局部单位对应多少UV”的换算比例。
    /// </summary>
    private Vector2 getConvertVect()
    {
        Vector2 uvWH = getUvWidAndHei();

        float wid = rectTransform.rect.width;
        float hei = rectTransform.rect.height;

        // wid或hei为0时会出现除零问题，应先判空。
        return new Vector2(
            uvWH.x / wid,
            uvWH.y / hei
        );
    }
}
