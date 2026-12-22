-- 案例3：技能CD。
-- 思路：percent从0增加到1，CircleImage根据percent重新生成圆形UI网格。

-- 注意：原文虽然叫“案例3”，模块变量仍然叫case2；只是命名问题，不影响table功能。
local case2 = {}

-- xLua通过CS访问C#类型，下面只是建立短名称。
local UnityEngine = CS.UnityEngine
local Vector3 = CS.UnityEngine.Vector3
local Color = CS.UnityEngine.Color
local Time = CS.UnityEngine.Time

-- 原文定义了UI，但后面没有使用，可以删除。
local UI = CS.UnityEngine.UI

-- 保存运行时创建的CircleImage组件，update中需要不断修改它的percent。
local image

-- 原文定义了updateNum，但后面没有读取或修改，可以删除。
local updateNum = 0

case2.init = function()
    -- 创建一个普通GameObject。
    local imageObject = UnityEngine.GameObject("Image")

    -- 给它添加RectTransform，使其成为UI变换对象。
    -- 更稳妥的方式是创建GameObject时直接指定typeof(RectTransform)。
    local rectTransform = imageObject:AddComponent(
        typeof(UnityEngine.RectTransform)
    )

    -- 查找场景中的Canvas；原文没有判空，找不到时后面会报错。
    local canvas = UnityEngine.GameObject.Find("Canvas")
    local canvasRectTransform = canvas:GetComponent(
        typeof(UnityEngine.RectTransform)
    )

    -- 把Image放到Canvas下面。
    -- 建议使用SetParent(canvasRectTransform, false)，避免保留不合适的世界变换。
    imageObject.transform:SetParent(canvasRectTransform)

    -- anchoredPosition是Vector2类型；原文传Vector3依赖隐式转换。
    -- 位置是否为Canvas中心还取决于Anchor和Pivot。
    rectTransform.anchoredPosition = Vector3(0, 0, 0)

    -- CanvasRenderer负责提交UGUI几何。
    imageObject:AddComponent(typeof(UnityEngine.CanvasRenderer))

    -- CS.CircleImage是项目自定义的C#组件，不是Unity内置Image。
    -- 它继承Image，并额外提供public float percent。
    image = imageObject:AddComponent(typeof(CS.CircleImage))

    -- 白色表示不额外改变Sprite本身的颜色。
    image.color = Color.white

    -- TexManger同样是项目自定义C#单例，不是Unity API。
    -- getSpriteByAssetName("minmap")返回一个Sprite并赋给Image。
    -- “TexManger”和“minmap”可能是作者自己的命名或拼写，使用时必须有对应类和资源。
    image.sprite = CS.TexManger.Instance:getSpriteByAssetName("minmap")
end

-- 这个update不是Unity自动生命周期，必须由项目Lua驱动器每帧调用。
case2.update = function()
    -- percent达到1表示一轮5秒进度完成。
    -- 原文立即重置为0，所以效果会无限循环，不是只执行一次CD。
    if image.percent >= 1 then
        image.percent = 0
    end

    -- Time.deltaTime是上一帧耗时（秒）。
    -- 每秒增加约1/5，因此percent从0增长到1大约需要5秒。
    image.percent = image.percent + Time.deltaTime / 5

    -- percent只是普通public字段，修改它不会自动通知Image重建网格。
    -- SetVerticesDirty把“顶点数据已变化”标记交给Canvas更新系统；
    -- Unity会在后续Canvas重建阶段再次调用OnPopulateMesh。
    -- 它不是在这里立即直接调用ICanvasElement.Rebuild。
    image:SetVerticesDirty()
end

return case2
