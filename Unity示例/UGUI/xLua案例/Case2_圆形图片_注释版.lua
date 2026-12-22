-- 案例2：通过自定义的 CircleImage 组件生成圆形 UI 图片。
-- 注意：case2.init() 仍然需要由项目中的 Lua 管理器主动调用。

-- 创建当前 Lua 模块。
local case2 = {}

-- xLua 通过 CS 访问 C# 类型；这里建立局部别名。
local UnityEngine = CS.UnityEngine
local Vector2 = CS.UnityEngine.Vector2
local Color = CS.UnityEngine.Color

case2.init = function()
    -- 查找场景中的 Canvas。
    -- 找不到时继续访问 canvas.transform 会报空引用，所以先判空。
    local canvas = UnityEngine.GameObject.Find("Canvas")
    if canvas == nil then
        UnityEngine.Debug.LogError("场景中没有找到名为 Canvas 的物体")
        return
    end

    -- 创建 UI 对象时直接指定 RectTransform。
    -- 原文是先创建普通 GameObject，再 AddComponent<RectTransform>；
    -- 直接在构造时指定更加明确，因为 UI 应使用 RectTransform。
    local imageObject = UnityEngine.GameObject(
        "CircleImage",
        typeof(UnityEngine.RectTransform)
    )

    local rectTransform = imageObject:GetComponent(
        typeof(UnityEngine.RectTransform)
    )

    -- 放到 Canvas 下；false 表示使用新父物体下的本地 UI 变换。
    imageObject.transform:SetParent(canvas.transform, false)

    -- 锚点、Pivot 都设置在中心，anchoredPosition=0 就是 Canvas 中心。
    rectTransform.anchorMin = Vector2(0.5, 0.5)
    rectTransform.anchorMax = Vector2(0.5, 0.5)
    rectTransform.pivot = Vector2(0.5, 0.5)
    rectTransform.anchoredPosition = Vector2.zero

    -- 圆形 UI 最好使用正方形 RectTransform。
    rectTransform.sizeDelta = Vector2(300, 300)

    -- CircleImage 继承自 UnityEngine.UI.Image。
    -- CS.CircleImage 表示访问项目自己编写的 C# 类型，不是 Unity 内置组件。
    -- Image/Graphic 通常会要求 CanvasRenderer；这里显式添加以便看清结构。
    imageObject:AddComponent(typeof(UnityEngine.CanvasRenderer))
    local image = imageObject:AddComponent(typeof(CS.CircleImage))

    -- Color 会与 Sprite 采样到的颜色相乘；白色表示保留原图颜色。
    image.color = Color.white

    -- 原文没有给 image.sprite 赋值，因此只能得到默认白色圆或错误 UV，
    -- 并不能显示真正的头像。实际项目必须提供一个 Sprite。
    -- 例如资源位于 Assets/Resources/UI/Avatar.png 时，可以这样加载：
    --
    -- local avatarSprite = UnityEngine.Resources.Load(
    --     "UI/Avatar",
    --     typeof(UnityEngine.Sprite)
    -- )
    -- image.sprite = avatarSprite

    -- 开启后，CircleImage 可以参与 GraphicRaycaster 的 UI 点击检测。
    image.raycastTarget = true
end

-- 返回模块。
return case2
