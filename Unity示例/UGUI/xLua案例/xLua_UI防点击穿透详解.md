# xLua：UI 遮挡时禁止点击场景物体

> Unity 2022 LTS。案例目标：点击三维 Cube 时切换颜色；如果指针位于可射线检测的 UI 上，则不再进行场景物理射线检测。

## 1. 这段代码不是什么

- 它不是纯 C#，而是通过 xLua 的 `CS` 桥接调用 Unity C# API。
- `case1.update` 不是 Unity 自动识别的 MonoBehaviour 生命周期函数，必须由项目中的 Lua 管理器在 C# `Update` 中主动调用。
- UGUI 不会自动阻止后续的三维射线检测。代码之所以不点穿，是因为先用 GraphicRaycaster 检查 UI，命中后主动 `return`，从而不再调用 PhysicsRaycaster。
- `CS.CheckIsClickUI` 不是 Unity API，而是文章作者自己编写的 C# 单例；后续提供的源码确认它分别使用 GraphicRaycaster 和 PhysicsRaycaster。

## 2. Lua 模块结构

```lua
local case1 = {}
```

- `{}` 创建一个 Lua table。
- `local` 让变量只在当前 Lua 文件/模块内有效。
- 后面把 `init`、`update` 等函数放进 table，相当于导出一个模块对象。

```lua
case1.init = function()
end

case1.update = function()
end

return case1
```

其他 Lua 文件可以这样使用：

```lua
local case1 = require("case1")
case1.init()

-- 必须由项目自己的Lua驱动器每帧调用
case1.update()
```

## 3. `CS`、类型别名和 `typeof`

```lua
local UnityEngine = CS.UnityEngine
local Vector3 = CS.UnityEngine.Vector3
local PrimitiveType = CS.UnityEngine.PrimitiveType
local Color = CS.UnityEngine.Color
local Input = CS.UnityEngine.Input
```

- xLua 提供 `CS` 全局入口，用于访问 C# 命名空间和类型。
- `CS.UnityEngine.Vector3` 就是 C# 的 `UnityEngine.Vector3`。
- 给类型建立局部别名只是缩短代码，也能减少每次沿 `CS.UnityEngine...` 查找的书写成本。
- Lua 行尾的分号可写可不写，原文的分号没有特殊作用。

```lua
typeof(UnityEngine.RectTransform)
```

`typeof` 是 xLua 常用辅助函数，用于取得 C# 的 `System.Type`，这样才能调用以下非泛型重载：

```csharp
gameObject.AddComponent(Type type);
gameObject.GetComponent(Type type);
```

### 点与冒号

```lua
Type.StaticMethod()      -- C#静态方法通常使用点
object:InstanceMethod() -- C#实例方法通常使用冒号
```

Lua 中：

```lua
object:Method(x)
```

语法上等价于：

```lua
object.Method(object, x)
```

所以这些写法比较合理：

```lua
GameObject.CreatePrimitive(...) -- 静态方法
GameObject.Find("Canvas")       -- 静态方法
Input.GetMouseButtonDown(0)     -- 静态方法

transform:SetParent(...)        -- 实例方法
renderer.material:SetColor(...) -- 实例方法
```

原文的 `Input:GetMouseButtonDown(0)` 建议改成 `Input.GetMouseButtonDown(0)`；冒号会额外传入一个 self，可能导致静态方法重载匹配失败。

## 4. 模块状态变量

```lua
local cubeObject = nil
local clickNum = 0
```

- `cubeObject` 保存运行时创建的 Cube，初始没有对象，所以是 `nil`。
- `clickNum` 保存有效点击次数。
- 变量定义在函数外，因此 `init` 和 `update` 都能访问；但因为有 `local`，其他 Lua 模块不能直接访问。

## 5. 创建 Cube

```lua
cubeObject = UnityEngine.GameObject.CreatePrimitive(PrimitiveType.Cube)
```

`CreatePrimitive(Cube)` 不只创建一个空 GameObject，还会给它准备常用组件：

- Transform
- MeshFilter
- MeshRenderer
- BoxCollider

BoxCollider 很重要：摄像机发出的 `Physics.Raycast` 依靠 Collider 命中它，而不是依靠看得见的 MeshRenderer。

```lua
local initPosOffset = Vector3(0, 0, 10)
cubeObject.transform.position = Vector3.zero + initPosOffset
```

- `Vector3.zero` 是 `(0,0,0)`。
- 加上 `(0,0,10)` 后等于把 Cube 放到世界坐标 `(0,0,10)`。
- 这里写成 `Vector3.zero + offset` 只是演示向量相加，直接赋值 `initPosOffset` 也可以。
- Cube 是否真的出现在画面中央，还取决于主摄像机的位置和朝向。

```lua
cubeObject.transform.localScale = Vector3(2, 2, 2)
```

把局部缩放设置为两倍。因为 Cube 没有额外父物体，此时局部缩放基本就是其世界显示缩放。

```lua
cubeObject.transform.eulerAngles = Vector3(16, 21, 0)
```

- 使用欧拉角设置世界旋转，单位是度。
- 分别绕 X、Y、Z 轴旋转 16、21、0 度。

## 6. 动态创建 UI Image

```lua
local imageObject = UnityEngine.GameObject("Image")
```

调用 C# 构造函数，新建一个名为 Image 的 GameObject。普通 GameObject 默认带 Transform，而 UGUI 元素应使用 RectTransform。更稳妥的做法是在创建时指定 RectTransform：

```lua
local imageObject = UnityEngine.GameObject(
    "Image",
    typeof(UnityEngine.RectTransform)
)
```

Transform 与 RectTransform 不能作为两个独立 Transform 同时存在。创建 UI 对象时直接指定 RectTransform，比先创建普通 GameObject 再尝试添加更明确。

```lua
local canvas = UnityEngine.GameObject.Find("Canvas")
```

- 在当前已加载场景中按名字寻找一个激活的 GameObject。
- 查找不到会得到空引用，后面的 `GetComponent` 就会报错。
- 正式项目通常由 Inspector/C# 注入引用，或者缓存查找结果，不应频繁使用 `GameObject.Find`。

```lua
local canvasRectTransform =
    canvas:GetComponent(typeof(UnityEngine.RectTransform))
```

取得 Canvas 的 RectTransform。默认屏幕 UI Canvas 一般具备 RectTransform。

```lua
imageObject.transform:SetParent(canvasRectTransform)
```

把 Image 放到 Canvas 下，否则普通屏幕 UGUI 不会由该 Canvas 渲染。建议明确传 `false`：

```lua
imageObject.transform:SetParent(canvasRectTransform, false)
```

`false` 表示设置父物体后采用适合新父物体的本地变换，不保留创建前的世界位置、旋转和缩放；动态创建 UI 时通常更符合预期。

```lua
rectTransform.anchoredPosition = Vector3(0, 0, 0)
```

- `anchoredPosition` 是 UI RectTransform 相对于锚点参考位置的二维偏移，概念上应使用 Vector2。
- `(0,0)` 不一定永远代表屏幕左下或正中心，它取决于 Anchor Min/Max、Pivot 和父 RectTransform。
- 建议同时明确锚点、Pivot 和大小：

```lua
rectTransform.anchorMin = CS.UnityEngine.Vector2(0.5, 0.5)
rectTransform.anchorMax = CS.UnityEngine.Vector2(0.5, 0.5)
rectTransform.pivot = CS.UnityEngine.Vector2(0.5, 0.5)
rectTransform.anchoredPosition = CS.UnityEngine.Vector2.zero
rectTransform.sizeDelta = CS.UnityEngine.Vector2(300, 300)
```

原代码没有设置大小，因此实际阻挡范围取决于动态创建 RectTransform 时得到的尺寸。

```lua
imageObject:AddComponent(typeof(UnityEngine.CanvasRenderer))
local image = imageObject:AddComponent(typeof(UnityEngine.UI.Image))
```

- CanvasRenderer 是 UGUI Graphic 向 Canvas 提交几何和材质数据的底层渲染组件。
- Image 是真正提供 Sprite、Color、Raycast Target 等 UI 功能的 Graphic。
- Image 本身要求 CanvasRenderer；很多情况下添加 Image 时 Unity 会补齐所需组件，手动添加是为了明确构造过程。

```lua
image.color = Color.red
```

Image 的颜色是与其纹理颜色相乘的 Tint。即使没有设置 Source Image，Image 也可使用默认白色纹理区域显示为红色矩形。

新 Image 的 `raycastTarget` 通常为 true，这才使 GraphicRaycaster 能把它当作指针射线目标：

```lua
image.raycastTarget = true
```

Alpha 为 0 的透明 Image，只要 Raycast Target 仍开启，也可以作为不可见的点击阻挡区域。

## 7. UI 检测函数

原文：

```lua
local function checkClickUI()
    checkUtil = CS.CheckIsClickUI.Instance
    res = checkUtil:isClickUI()
    return res
end
```

### 自定义 C# 单例和 GraphicRaycaster

`CS.CheckIsClickUI.Instance` 表示访问 C# 类型的静态单例属性。`UnitySingleton<T>` 和 `CheckIsClickUI` 都不是 Unity 内置类型，而是项目代码；实际的 `isClickUI` 会寻找一个 GraphicRaycaster，创建 PointerEventData，并把 `Input.mousePosition` 写入 position，最后执行：

```csharp
graphicRaycaster.Raycast(eventData, results);
return results.Count > 0;
```

GraphicRaycaster 判断链通常需要：

1. 场景里存在 EventSystem。
2. EventSystem 上存在匹配输入系统的 Input Module。
3. Canvas 上存在 GraphicRaycaster。
4. Image/Text 等 Graphic 的 Raycast Target 开启。
5. CanvasGroup 的 Blocks Raycasts 没有关闭。
6. 物体及 Canvas 处于激活状态。

这个实现只找一个 GraphicRaycaster；存在多个 Canvas 时可能漏掉其他 Canvas。每次调用还会执行 FindObjectOfType，并创建 PointerEventData 和 List，适合演示但不适合高频复杂项目。

### Lua 变量作用域错误

原文中的 `checkUtil` 和 `res` 没有 `local`，因此会写入 Lua 全局环境。应改成：

```lua
local function checkClickUI()
    local checkUtil = CS.CheckIsClickUI.Instance
    local result = checkUtil:isClickUI()
    return result
end
```

也可以直接返回：

```lua
local function checkClickUI()
    local checkUtil = CS.CheckIsClickUI.Instance
    return checkUtil ~= nil and checkUtil:isClickUI()
end
```

## 8. 场景物体检测函数

```lua
local function checkClickObject()
    local checkUtil = CS.CheckIsClickUI.Instance
    return checkUtil:isClickObject()
end
```

实际的 `isClickObject` 会寻找一个挂在 Camera 上的 PhysicsRaycaster，使用相同鼠标坐标创建 PointerEventData，然后执行：

```csharp
physicsRaycaster.Raycast(eventData, results);
return results.Count > 0;
```

执行过程：

```text
Input.mousePosition（屏幕像素坐标）
    ↓ PointerEventData.position
PhysicsRaycaster使用自己的Event Camera生成三维射线
    ↓
检测可见层和Event Mask范围内的Collider
    ↓
只判断RaycastResult数量是否大于0
```

因此点击其他带 Collider 的物体也可能导致 Cube 变色。正式代码应检查 `results[i].gameObject`，或者传入 cubeObject 进行比较，并可用 Camera Culling Mask 与 PhysicsRaycaster Event Mask 限制可点击层。

## 9. Lua 的 Update 逻辑

```lua
if Input.GetMouseButtonDown(0) and cubeObject then
```

- `GetMouseButtonDown(0)` 只在鼠标左键从未按下变为按下的那一帧返回 true。
- `GetMouseButton(0)` 是按住期间每帧为 true。
- `GetMouseButtonUp(0)` 是松开的那一帧为 true。
- `and cubeObject` 用来确认变量不是 nil；如果 Unity 对象已经被 Destroy，Lua 代理仍可能存在，应再注意 Unity 的销毁对象判空语义。

```lua
if checkClickUI() then
    return
end
```

这是防点击穿透的关键。命中 UI 就提前退出本次 Lua update，不执行后面的 PhysicsRaycaster 检测。

```lua
if not checkClickObject() then
    return
end
```

没有命中目标 Cube，同样提前退出。

注意：UI 检测和物理检测是两个独立系统：

```text
GraphicRaycaster + EventSystem → 检测UGUI
PhysicsRaycaster + Collider    → 检测3D物体
```

UI 不会自动让 PhysicsRaycaster 失效，必须由业务代码决定先检查哪一个以及命中后是否继续。

## 10. 获取材质并切换颜色

```lua
material = cubeObject
    :GetComponent(typeof(UnityEngine.MeshRenderer)).material
```

- GetComponent 找到 MeshRenderer。
- `.material` 取得该 Renderer 专用的材质实例；第一次访问可能从 sharedMaterial 克隆实例，避免修改同材质的所有对象。
- 原文的 `material` 没有 local，会污染全局环境。
- 不建议每次点击都重新 GetComponent，应该在 init 时缓存 MeshRenderer 或 Material。
- 使用完动态实例材质后，长期运行/频繁创建对象的项目要考虑销毁和资源生命周期。

```lua
if clickNum % 2 == 0 then
    material:SetColor("_Color", Color.blue)
else
    material:SetColor("_Color", Color.green)
end
```

`%` 是取余：

- 0、2、4 等偶数对 2 取余为 0，所以设置蓝色。
- 1、3、5 等奇数对 2 取余为 1，所以设置绿色。

第一次有效点击 clickNum 为 0，因此先变蓝；第二次变绿，之后交替。

`_Color` 是 Built-in Standard 等 Shader 常见颜色属性；URP Lit 通常使用 `_BaseColor`。更稳妥的做法是根据 Shader 检查属性：

```csharp
material.HasProperty("_BaseColor")
```

或者使用当前 Shader 已标记的主颜色属性。

```lua
clickNum = clickNum + 1
```

只有通过 UI 检测、命中 Cube 并完成颜色修改后，点击次数才增加。点击 UI 或空白区域不会改变奇偶状态。

## 11. 原例的关键问题汇总

1. `CheckIsClickUI` 的 C# 实现未提供，代码不完整。
2. `case1.update` 需要外部 LuaBehaviour/管理器每帧调用，不是 Unity 自动生命周期。
3. C# 静态方法 `Input.GetMouseButtonDown` 应使用点调用。
4. `checkUtil`、`res`、`material` 应声明为 local。
5. 创建 UI 时最好直接指定 RectTransform，而不是先创建普通 Transform 再处理。
6. `SetParent` 建议使用 `SetParent(parent, false)`。
7. anchoredPosition 概念上是 Vector2，并应明确 Anchor、Pivot、sizeDelta。
8. 必须确认场景中有 Canvas、EventSystem、GraphicRaycaster 和正确的 Input Module。
9. Image 必须处于可射线检测状态；关闭 Raycast Target 后就不会起到阻挡作用。
10. 场景射线应确认命中的是 Cube，而不只是任意 Collider。
11. MeshRenderer 和 Material 应缓存；`.material` 涉及材质实例。
12. `_Color` 与 `_BaseColor` 取决于渲染管线和 Shader。
13. 当前实现只使用 Input.mousePosition，移动端多触点需要另外处理 pointerId/fingerId。

## 12. 最终应记住的本质

```text
鼠标/触摸输入
    ↓
EventSystem + GraphicRaycaster检查UI
    ├── 命中UI：return，不检测场景
    └── 未命中：PhysicsRaycaster使用Event Camera
                    ↓
                检查三维Collider
                    ↓
                命中目标后执行游戏逻辑
```

这是 UI 与三维场景输入同时存在时最常见的“先 UI、后场景”输入优先级处理方式。
