using System.Collections.Generic; // List<T> 所在命名空间。
using UnityEngine;                // MonoBehaviour、Input、FindObjectOfType 等。
using UnityEngine.EventSystems;   // EventSystem、PointerEventData、RaycastResult、PhysicsRaycaster。
using UnityEngine.UI;             // GraphicRaycaster。

// UnitySingleton<T> 不是 Unity 自带类，而是当前项目自定义的泛型单例基类。
// 它通常继承 MonoBehaviour，并提供 public static T Instance。
// 前面的 Lua 正是通过 CS.CheckIsClickUI.Instance 取得这个组件实例。
public class CheckIsClickUI : UnitySingleton<CheckIsClickUI>
{
    /// <summary>
    /// 判断当前鼠标位置是否命中了 UGUI 元素。
    /// </summary>
    public bool isClickUI()
    {
        // 在场景中寻找一个激活的 GraphicRaycaster。
        // GraphicRaycaster 通常挂在 Canvas 上，负责检测 Image、Text 等 UGUI Graphic。
        // 注意：FindObjectOfType 每次调用都会查找场景；如果存在多个 Canvas，
        // 它也只会返回其中一个，因此正式项目更适合缓存或由 Inspector 赋值。
        GraphicRaycaster graphicRaycaster =
            FindObjectOfType<GraphicRaycaster>();

        // 使用当前 EventSystem 创建一份指针事件数据。
        // EventSystem.current 为空时，这里无法正常工作，场景中必须存在 EventSystem。
        PointerEventData eventData =
            new PointerEventData(EventSystem.current);

        // pressPosition 表示本次按下起点。
        // 这里只做一次 Raycast 时，真正关键的是下面的 position；
        // 设置 pressPosition 对当前检测结果通常没有必要。
        eventData.pressPosition = Input.mousePosition;

        // position 是 GraphicRaycaster 实际用于射线检测的当前屏幕坐标。
        eventData.position = Input.mousePosition;

        // 创建结果列表，Raycast 命中的 UI 会作为 RaycastResult 加入这里。
        // 每次调用都 new List 会产生托管分配；频繁检测时可以把 List 缓存为字段并 Clear。
        List<RaycastResult> results = new List<RaycastResult>();

        // 从当前鼠标屏幕坐标对这个 Canvas 发射 UI 射线。
        // 能否命中还取决于 Raycast Target、CanvasGroup.BlocksRaycasts、
        // UI 是否激活、是否位于该 Canvas 等条件。
        graphicRaycaster.Raycast(eventData, results);

        // 只要命中了至少一个 UI，就返回 true。
        // 这里没有判断具体命中了哪个 UI；可通过 results[i].gameObject 查看目标。
        return results.Count > 0;
    }

    /// <summary>
    /// 判断当前鼠标位置是否命中了 PhysicsRaycaster 可检测的三维物体。
    /// </summary>
    public bool isClickObject()
    {
        // 在场景中寻找一个激活的 PhysicsRaycaster。
        // PhysicsRaycaster 通常挂在 Camera 上，它会根据摄像机和鼠标位置
        // 对带 Collider 的三维物体进行检测。
        // 它不是 Physics.Raycast 方法，而是 EventSystem 的一个 BaseRaycaster 组件。
        PhysicsRaycaster physicsRaycaster =
            FindObjectOfType<PhysicsRaycaster>();

        // 创建指针事件数据，仍然依赖场景中的 EventSystem。
        PointerEventData eventData =
            new PointerEventData(EventSystem.current);

        // 记录按下位置；对本次单纯 Raycast 来说通常不是必需字段。
        eventData.pressPosition = Input.mousePosition;

        // 当前鼠标屏幕坐标，PhysicsRaycaster 会根据自己的 Event Camera
        // 把这个屏幕点转换成一条三维世界射线。
        eventData.position = Input.mousePosition;

        // 保存 PhysicsRaycaster 命中的结果。
        List<RaycastResult> results = new List<RaycastResult>();

        // 检测摄像机射线经过的三维 Collider。
        // 检测范围还会受到 Camera Culling Mask 和 PhysicsRaycaster Event Mask 影响。
        physicsRaycaster.Raycast(eventData, results);

        // 只要命中任意一个可检测的三维物体就返回 true。
        // 这段代码没有确认命中的就是前面创建的 Cube。
        // 因此场景里存在其他 Collider 时，点击其他物体也可能让 Lua 中的 Cube 变色。
        return results.Count > 0;
    }
}
