-- 案例5：通过xLua动态创建3D循环滚动图的根节点。
--
-- 这段Lua只负责“创建对象并挂组件”，不包含真正的轮播算法；
-- 图片创建、位置计算、缩放、排序和拖拽切换都由C# Scroll3DImage完成。
local case5 = {}

-- 缓存UnityEngine命名空间，后面不必反复写CS.UnityEngine。
local UnityEngine = CS.UnityEngine

-- 原代码声明了Color，但后面没有使用，可以删除。
local Color = CS.UnityEngine.Color

case5.init = function()
    -- 按名称在场景中寻找Canvas。
    -- 注意：场景中必须存在名称恰好为Canvas的对象；找不到会返回nil。
    local canvas = UnityEngine.GameObject.Find("Canvas")

    if canvas == nil then
        UnityEngine.Debug.LogError("没有找到名为Canvas的对象")
        return
    end

    -- 创建轮播图的根GameObject。
    -- 原文没有写local，会把scroll3DImage变成Lua全局变量；这里改成局部变量，
    -- 避免与其他Lua模块使用的同名变量互相覆盖。
    local scroll3DImage = UnityEngine.GameObject("scroll3DImage")

    -- 给根对象添加RectTransform，使它可以作为UGUI节点使用。
    -- 原文的rect同样没有local，这里也改为局部变量。
    local rect = scroll3DImage:AddComponent(
        typeof(UnityEngine.RectTransform)
    )

    -- 挂到Canvas下面。
    -- 第二个参数false表示保留本地UI坐标，而不是保留创建前的世界坐标；
    -- 运行时创建UI时通常明确传false更稳妥。
    rect:SetParent(canvas.transform, false)

    -- 添加C#自定义组件。
    -- Unity随后会按生命周期调用它的Start和Update；
    -- 真正的图片生成及轮播逻辑位于Scroll3DImage.cs。
    scroll3DImage:AddComponent(
        typeof(CS.Scroll3DImage)
    )
end

-- 把模块表交给外部Lua管理器，外部可以调用case5.init()。
return case5
