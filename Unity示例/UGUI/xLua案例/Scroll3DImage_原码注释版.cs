using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// DOTween第三方插件命名空间。
// 没有安装DOTween时，DOAnchorPos和DOScale都无法编译。
using DG.Tweening;

/// <summary>
/// 伪3D循环滚动图片组件。
///
/// 这份教程代码没有真正使用3D坐标或圆周sin/cos：
/// 1. GetX用分段线性函数计算横向位置；
/// 2. GetScale根据顺序计算近大远小；
/// 3. 按缩放排序后用SetSiblingIndex处理前后遮挡；
/// 4. 松开鼠标时整体轮换一次Order。
///
/// 外部依赖：
/// - ScrollImage：教程项目自定义组件，本段代码没有给出；
/// - TexManger：教程项目的资源管理单例，不是Unity内置类型；
/// - DOTween：第三方补间动画插件。
/// </summary>
public class Scroll3DImage : MonoBehaviour,
    IDragHandler,
    IEndDragHandler
{
    // 需要生成多少张图片。
    // 注意：必须大于0，否则后面的1/itemNum会除以0。
    public int itemNum = 4;

    // 缓存上一次的数量；Update中发现数量改变时重新创建所有Item。
    private int itemNumCache = 4;

    // 原文名称animalTime应为animationTime。
    // DOTween接受float时间，但这里声明成int，导致Wait中的1/2发生整数除法。
    private int animalTime = 1;

    // 最后方图片使用的最小缩放。
    // 原文Scaler应为Scale；X/Y同时缩放才能避免图片变形。
    public Vector3 minScaler =
        new Vector3(0.5f, 0.5f, 1f);

    // 最前方图片使用的最大缩放。
    public Vector3 maxScaler = Vector3.one;

    // 当前滚动图根节点的RectTransform。
    private RectTransform rectTransform;

    // 保存所有ScrollImage，主要按照创建顺序遍历并修改Order。
    public List<ScrollImage> imageObjects;

    // 用于排序显示层级的临时列表。
    // 原文cahceList拼写错误，应为cacheList。
    public List<ScrollImage> cahceList;

    private void Start()
    {
        imageObjects = new List<ScrollImage>();
        cahceList = new List<ScrollImage>();

        itemNumCache = itemNum;

        rectTransform = GetComponent<RectTransform>();

        // Lua已经给根对象添加RectTransform，所以这里可以取得。
        // 将轮播区域设置为800×600，并放到父节点锚点位置。
        rectTransform.sizeDelta = new Vector2(800f, 600f);
        rectTransform.anchoredPosition = Vector2.zero;

        InitSpriteRes();
    }

    private void Update()
    {
        // 每帧检查itemNum是否改变。
        // 正式项目通常通过属性、公开刷新方法或OnValidate处理，
        // 不必在数量长期不变时每帧检查。
        Fresh();
    }

    /// <summary>
    /// itemNum变化后重新生成全部图片。
    /// 原方法名fresh不符合C#常用的PascalCase命名，这里只修正命名。
    /// </summary>
    private void Fresh()
    {
        if (itemNum == itemNumCache)
            return;

        itemNumCache = itemNum;
        InitSpriteRes();
    }

    /// <summary>
    /// 销毁旧Item并重新生成指定数量的图片。
    /// </summary>
    private void InitSpriteRes()
    {
        // Destroy会延迟到当前帧结束时真正销毁，
        // 但列表可以立即清空并重新保存新Item。
        for (int i = 0; i < imageObjects.Count; i++)
        {
            Destroy(imageObjects[i].gameObject);
        }

        imageObjects.Clear();
        cahceList.Clear();

        if (itemNum <= 0)
        {
            Debug.LogError("itemNum必须大于0");
            return;
        }

        // 创建一个临时模板，之后循环Instantiate。
        GameObject template = CreateItemTemplate();

        // 用于给每张测试图片设置不同的灰度，方便观察Item顺序。
        float offsetColor = 1f / itemNum;

        // 从itemNum-1倒序创建到0。
        for (int i = itemNum - 1; i >= 0; i--)
        {
            GameObject item = Instantiate(template);

            // ScrollImage是教程自定义类，预计负责保存Order、设置父节点、
            // 返回RectTransform以及接收SetScrollImageData。
            ScrollImage scrollImage =
                item.AddComponent<ScrollImage>();

            scrollImage.SetParent(transform);

            // 测试颜色：i越大越接近白色，i越小越接近黑色。
            float gray = offsetColor * i;
            item.GetComponent<Image>().color =
                new Color(gray, gray, gray, 1f);

            imageObjects.Add(scrollImage);
            scrollImage.Order = i;

            // 根据Order计算横向位置和缩放。
            float x = GetX(scrollImage.Order);
            RectTransform itemRect =
                scrollImage.GetRectTransform();

            itemRect.sizeDelta = new Vector2(200f, 200f);
            itemRect.anchoredPosition = new Vector2(x, 0f);
            itemRect.localScale = GetScale(i);

            cahceList.Add(scrollImage);
        }

        // 按缩放从小到大排序：小图先画，大图后画，
        // 让视觉上靠前的大图片盖住后面的小图片。
        cahceList.Sort(CacheListSort);

        for (int i = 0; i < cahceList.Count; i++)
        {
            cahceList[i].transform.SetSiblingIndex(i);
        }

        // 临时模板不需要显示，生成完所有克隆后销毁。
        Destroy(template);
    }

    /// <summary>
    /// 按图片X缩放从小到大排序。
    /// </summary>
    private static int CacheListSort(
        ScrollImage x,
        ScrollImage y)
    {
        // 原代码只返回1或-1，相等时也返回-1，违反比较器约定。
        // CompareTo可以正确返回负数、0或正数。
        return x.GetRectTransform().localScale.x.CompareTo(
            y.GetRectTransform().localScale.x
        );
    }

    /// <summary>
    /// 根据Order取得Item横向坐标。
    /// </summary>
    public float GetX(int index)
    {
        float gradient = GetGradient(index);

        // GetGradient范围约为-0.25～0.25，乘2倍宽度后，
        // Item最大横向偏移约为根节点宽度的一半。
        return 2f * rectTransform.rect.width * gradient;
    }

    /// <summary>
    /// 把0～1的循环进度转换成左右往返的位置梯度。
    /// 这是一条分段线性折线，不是真正的sin圆周轨迹。
    /// </summary>
    public float GetGradient(int index)
    {
        float gradient = index / (float)itemNum;

        if (gradient >= 0f && gradient <= 0.25f)
        {
            // 0 → 0.25：中心向右移动。
            return gradient;
        }

        if (gradient > 0.25f && gradient <= 0.5f)
        {
            // 0.25 → 0.5：右侧回到中心。
            return 0.5f - gradient;
        }

        if (gradient > 0.5f && gradient <= 0.75f)
        {
            // 0.5 → 0.75：中心向左移动。
            return 0.5f - gradient;
        }

        // 0.75 → 1：左侧回到中心。
        return -(1f - gradient);

        // 原文在这里还有return gradient，但前面的所有分支已经return，
        // 因此那一行永远无法执行，属于不可达代码，已删除。
    }

    /// <summary>
    /// 根据Order取得近大远小的缩放。
    /// gradient=0时最大，接近0.5时最小，接近1时重新变大。
    /// </summary>
    public Vector3 GetScale(int index)
    {
        Vector3 offsetScale =
            (maxScaler - minScaler) / 0.5f;

        float gradient = index / (float)itemNum;

        // index范围是0～itemNum-1，因此gradient通常不会真正等于1。
        if (gradient == 0f || gradient == 1f)
            return maxScaler;

        if (gradient == 0.5f)
            return minScaler;

        if (gradient > 0f && gradient < 0.5f)
        {
            return maxScaler
                - gradient * offsetScale;
        }

        return maxScaler
            - (1f - gradient) * offsetScale;
    }

    /// <summary>
    /// 创建用于克隆的临时Item模板。
    /// </summary>
    private GameObject CreateItemTemplate()
    {
        GameObject template = new GameObject("Item");

        // Image依赖CanvasRenderer和RectTransform，Unity会处理所需UI组件。
        Image image = template.AddComponent<Image>();

        // TexManger不是Unity API，而是教程项目的自定义资源管理器。
        // 类名很可能原本想写成TexManager。
        Sprite sprite =
            TexManger.Instance.getSpriteByAssetName("minmap");

        image.sprite = sprite;
        return template;
    }

    /// <summary>
    /// 拖动期间持续调用。
    /// 原代码只读取delta但没有使用，所以拖动过程中图片不会跟手移动。
    /// </summary>
    public void OnDrag(PointerEventData eventData)
    {
        Vector2 delta = eventData.delta;

        // 当前案例没有使用delta。
        // 若要实现跟手滚动，应在这里累计拖动距离并更新角度/位置。
    }

    /// <summary>
    /// 拖动结束后，根据最后一次Pointer delta的X方向轮换一次。
    /// </summary>
    public void OnEndDrag(PointerEventData eventData)
    {
        Vector2 delta = eventData.delta;

        // 问题：delta只是最后一个事件的位移，不是整次拖动总距离；
        // 用户拖完停一下再松手时，delta可能接近0。
        ChangeOrder(delta.x);
    }

    /// <summary>
    /// 所有Item的Order统一加1或减1，并循环到另一端。
    /// </summary>
    public void ChangeOrder(float offsetX)
    {
        // 原代码offsetX等于0时也会得到-1，轻点一下也可能切图。
        // 正式项目应增加拖动阈值。
        int moveX = offsetX > 0f ? 1 : -1;

        for (int i = 0; i < imageObjects.Count; i++)
        {
            int nextIndex = imageObjects[i].Order + moveX;

            if (nextIndex < 0)
            {
                nextIndex = imageObjects.Count - 1;
            }
            else if (nextIndex > imageObjects.Count - 1)
            {
                nextIndex = 0;
            }

            imageObjects[i].Order = nextIndex;

            // 具体行为取决于缺失的ScrollImage实现。
            imageObjects[i].SetScrollImageData(nextIndex);
        }

        cahceList.Clear();

        for (int i = 0; i < imageObjects.Count; i++)
        {
            UpdateData(imageObjects[i]);
            cahceList.Add(imageObjects[i]);
        }

        cahceList.Sort(CacheListSort);

        // 原代码开始Tween后立即改变兄弟顺序。
        // 如果希望图片运动到交叉位置时再切换前后关系，需要使用协程、
        // DOTween回调或根据实时depth更新排序。
        for (int i = 0; i < cahceList.Count; i++)
        {
            cahceList[i].transform.SetSiblingIndex(i);
        }
    }

    /// <summary>
    /// 原文准备等待一半动画时间后再切换层级，但这个协程没有被启动。
    /// </summary>
    private IEnumerator Wait()
    {
        // 原写法animalTime/2是整数除法：1/2等于0。
        // 改成2f才能得到0.5秒。
        yield return new WaitForSeconds(animalTime / 2f);

        for (int i = 0; i < cahceList.Count; i++)
        {
            cahceList[i].transform.SetSiblingIndex(i);
        }
    }

    /// <summary>
    /// 根据新的Order播放位置和缩放动画。
    /// </summary>
    public void UpdateData(ScrollImage scrollImage)
    {
        float newX = GetX(scrollImage.Order);
        Vector3 newScale = GetScale(scrollImage.Order);

        RectTransform itemRect =
            scrollImage.GetRectTransform();

        // 防止用户连续拖拽时旧Tween与新Tween同时控制同一个RectTransform。
        itemRect.DOKill();

        itemRect.DOAnchorPos(
            new Vector2(newX, 0f),
            animalTime
        );

        itemRect.DOScale(
            newScale,
            animalTime
        );

        // 原代码先执行itemRect.localScale = newScale，随后又DOScale到newScale；
        // 起点和终点相同，因此看不到缩放动画。这里删除了那次立即赋值。
    }
}
