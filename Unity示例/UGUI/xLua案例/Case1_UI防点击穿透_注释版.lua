-- 案例目标：点击场景中的 Cube 时切换颜色；如果鼠标位于 UI 上，则不响应场景点击。
-- 注意：这个 Lua 文件需要由项目中的 xLua 管理器调用 case1.init()，并在每帧调用 case1.update()。

-- 创建一个 table 作为当前 Lua 模块，类似一个保存函数和状态的对象。
local case1 = {}

-- xLua 通过全局变量 CS 访问 C# 命名空间和类型。
-- 下面建立局部别名，后面就不必反复书写 CS.UnityEngine。
local UnityEngine = CS.UnityEngine
local Vector2 = CS.UnityEngine.Vector2
local Vector3 = CS.UnityEngine.Vector3
local PrimitiveType = CS.UnityEngine.PrimitiveType
local Color = CS.UnityEngine.Color
local Input = CS.UnityEngine.Input

-- 保存运行时创建的 Cube；初始还没有创建，所以为 nil。
local cubeObject = nil

-- 缓存 Cube 的材质，避免每次点击都 GetComponent。
local cubeMaterial = nil

-- 记录有效点击次数，用奇偶数在蓝色和绿色之间切换。
local clickNum = 0

-- 初始化函数。它不是 Unity 自动调用的 Awake/Start，需要由 Lua 管理器主动调用。
case1.init = function()
    -- CreatePrimitive 是 C# 静态方法，所以使用“.”调用。
    -- 创建 Cube 时，Unity 会同时创建 MeshFilter、MeshRenderer 和 BoxCollider。
    -- BoxCollider 使 Cube 能够被 Physics.Raycast 检测到。
    cubeObject = UnityEngine.GameObject.CreatePrimitive(PrimitiveType.Cube)

    -- 把 Cube 放到世界坐标 (0, 0, 10)。
    -- Vector3.zero 是 (0, 0, 0)，所以相加后的结果就是 initPosOffset。
    local initPosOffset = Vector3(0, 0, 10)
    cubeObject.transform.position = Vector3.zero + initPosOffset

    -- 设置 Cube 的局部缩放，三个方向都放大两倍。
    cubeObject.transform.localScale = Vector3(2, 2, 2)

    -- 设置世界欧拉角，单位为度：X=16、Y=21、Z=0。
    cubeObject.transform.eulerAngles = Vector3(16, 21, 0)

    -- 获取并缓存 MeshRenderer 的独立材质实例。
    -- renderer.material 第一次访问时可能创建材质实例，只修改当前 Cube。
    local meshRenderer = cubeObject:GetComponent(typeof(UnityEngine.MeshRenderer))
    cubeMaterial = meshRenderer.material

    -- 在场景中寻找名为 Canvas 的激活物体。
    -- 如果场景中没有该物体，GameObject.Find 会返回 nil。
    local canvas = UnityEngine.GameObject.Find("Canvas")
    if canvas == nil then
        UnityEngine.Debug.LogError("场景中没有找到名为 Canvas 的物体")
        return
    end

    -- 创建 UI 物体时直接指定 RectTransform。
    -- UGUI 元素应该使用 RectTransform，而不是普通 Transform。
    local imageObject = UnityEngine.GameObject(
        "Image",
        typeof(UnityEngine.RectTransform)
    )

    -- 取得 Image 物体自身的 RectTransform。
    local rectTransform = imageObject:GetComponent(typeof(UnityEngine.RectTransform))

    -- 把 Image 放到 Canvas 下面。
    -- false 表示不保留原来的世界坐标，而是使用适合新父物体的本地 UI 变换。
    imageObject.transform:SetParent(canvas.transform, false)

    -- 把锚点和 Pivot 都放在父 Canvas 中心。
    rectTransform.anchorMin = Vector2(0.5, 0.5)
    rectTransform.anchorMax = Vector2(0.5, 0.5)
    rectTransform.pivot = Vector2(0.5, 0.5)

    -- 相对于中心锚点的偏移为 0，因此 Image 位于 Canvas 中心。
    rectTransform.anchoredPosition = Vector2.zero

    -- 明确设置 UI 的宽高，同时也决定它能够阻挡点击的矩形区域。
    rectTransform.sizeDelta = Vector2(300, 300)

    -- CanvasRenderer 是 UGUI 的底层渲染组件。
    imageObject:AddComponent(typeof(UnityEngine.CanvasRenderer))

    -- 添加 Image 组件，使物体能够显示颜色/Sprite，并参与 UI 射线检测。
    local image = imageObject:AddComponent(typeof(UnityEngine.UI.Image))

    -- Image 使用红色；Color.red 等于 RGBA(1, 0, 0, 1)。
    image.color = Color.red

    -- 开启后，Canvas 的 GraphicRaycaster 才能检测到这个 Image。
    -- 即使把 Image 设为透明，只要此属性为 true，它通常仍能阻挡指针。
    image.raycastTarget = true
end

-- 检查鼠标当前是否位于可射线检测的 UI 上。
local function checkClickUI()
    -- CheckIsClickUI 不是 Unity 自带类型，而是原作者自己编写的 C# 单例。
    -- C# 场景中必须存在该组件，并在 Awake 中正确设置 Instance。
    local checkUtil = CS.CheckIsClickUI.Instance
    if checkUtil == nil then
        UnityEngine.Debug.LogError("没有找到 CheckIsClickUI.Instance")
        return false
    end

    -- 现在已经知道 isClickUI 的实际实现：
    -- 1. FindObjectOfType<GraphicRaycaster>() 找到一个 Canvas 射线器；
    -- 2. 用 Input.mousePosition 创建 PointerEventData；
    -- 3. 调用 GraphicRaycaster.Raycast；
    -- 4. results.Count > 0 就表示鼠标位置命中了 UI。
    return checkUtil:isClickUI()
end

-- 检查摄像机射线是否点击到场景物体。
local function checkClickObject()
    -- 这仍然依赖原作者自定义的 C# 单例。
    local checkUtil = CS.CheckIsClickUI.Instance
    if checkUtil == nil then
        return false
    end

    -- 现在已经知道 isClickObject 的实际实现：
    -- 1. FindObjectOfType<PhysicsRaycaster>() 找到相机上的射线器；
    -- 2. 用 Input.mousePosition 创建 PointerEventData；
    -- 3. 调用 PhysicsRaycaster.Raycast 检测三维 Collider；
    -- 4. results.Count > 0 就返回 true。
    -- 它仍然没有确认命中对象就是 cubeObject，而只是判断命中了任意物体。
    return checkUtil:isClickObject()
end

-- Lua 的每帧更新函数，需要由项目的 LuaBehaviour/管理器主动调用。
case1.update = function()
    -- GetMouseButtonDown(0) 只在鼠标左键刚按下的这一帧返回 true。
    -- Input 是 C# 静态类，因此这里使用“.”，不是“:”。
    if Input.GetMouseButtonDown(0) and cubeObject ~= nil then
        -- 第一步先判断 UI。
        -- 如果鼠标位于 Image 等可射线检测的 UI 上，直接结束本次 update。
        -- 这句 return 才是“UI 遮挡时不点击场景物体”的关键。
        if checkClickUI() then
            return
        end

        -- 只有没有点到 UI 时，才继续做场景物理射线检测。
        -- 没有命中目标物体同样结束本次 update。
        if not checkClickObject() then
            return
        end

        -- 点击次数为偶数时设为蓝色，为奇数时设为绿色。
        -- 第一次有效点击时 clickNum=0，因此先变成蓝色。
        if clickNum % 2 == 0 then
            -- Built-in Standard Shader 常使用 _Color。
            -- URP Lit 通常使用 _BaseColor，需要根据实际 Shader 调整。
            cubeMaterial:SetColor("_Color", Color.blue)
        else
            cubeMaterial:SetColor("_Color", Color.green)
        end

        -- 只有通过 UI 检测并真正命中物体后，点击次数才增加。
        clickNum = clickNum + 1
    end
end

-- 把当前模块返回给 require 它的其他 Lua 文件。
return case1
