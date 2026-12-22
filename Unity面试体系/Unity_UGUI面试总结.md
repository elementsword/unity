# Unity UGUI 面试总结

## 1. Canvas 渲染模式

### Screen Space - Overlay

直接覆盖在屏幕上，不需要指定相机，适合普通 HUD。

### Screen Space - Camera

通过指定相机渲染，可以与相机距离、后处理和其他渲染内容配合。

### World Space

UI 像场景物体一样存在于世界中，适合头顶血条、世界面板和 VR UI。

### 世界空间UI朝向：LookAt看位置与CameraForward跟方向

沿用本次学习示例的编号，1、2是一组相反方向，3、4是另一组相反方向：

对应用户提供的对比图：左侧 **1：LookAt · 看位置**，右侧 **3：CameraForward · 跟方向**。图中是俯视示意，箭头表示Transform的forward方向，不表示UI文字正面；CameraForward是本例的方案名称，不是一个独立的Unity组件或API。

- **1、2：对准摄像机这个点。** 朝向根据摄像机与UI的位置差计算（如 `camera.position - ui.position`，以及它的反方向），不依赖摄像机正看向哪里。
- **3、4：跟随摄像机的朝向。** 朝向使用摄像机的方向向量（如 `camera.forward`，以及它的反方向），不依赖摄像机与UI之间的位置差。

图中两个UI的区别：左侧UI A、UI B分别从自己的位置指向摄像机，因此两个箭头不一定平行；右侧两个UI都采用同一摄像机forward，因此两个箭头相互平行，并与摄像机箭头同向。选择正向还是反向，要结合UI的正面朝向约定判断，不能把forward直接当成文字正面。

最明显的对比：UI位置不变，摄像机站在原地，只改变观看方向。

```text
1、2：位置差没变 → UI的世界朝向不变。
3、4：摄像机朝向变了 → UI的世界朝向随之改变。
```

记忆：**1、2对准摄像机的位置；3、4跟随摄像机的方向。2与1反向，4与3反向。**

这里讨论的是世界空间UI的朝向计算，不是屏幕上的UI位置是否改变；假设UI位置与用于构造旋转的up方向固定。如果还使用 `camera.up`，相机滚转也可能影响最终旋转，不能仅凭“用了LookAt”就套用上述结论。

## 2. RectTransform

RectTransform 是 UI 使用的矩形布局 Transform。

- Anchor：相对父矩形的参考位置或拉伸范围；
- Pivot：自身旋转、缩放和定位的中心点；
- Anchored Position：相对 Anchor 的位置；
- Size Delta：相对锚点布局的尺寸差值。

Anchor 决定“跟父对象哪里走”，Pivot 决定“以自身哪里为中心”。

## 3. 分辨率适配

Canvas Scaler 常见配置：

```text
UI Scale Mode = Scale With Screen Size
Reference Resolution = 设计分辨率
Screen Match Mode = Match Width Or Height
```

宽高适配不能只靠一个缩放值，还要配合合理 Anchor、安全区域和横竖屏策略。

## 4. EventSystem 与射线

UI 点击依赖：

```text
EventSystem
Input Module
Canvas 上的 GraphicRaycaster
可射线检测的 Graphic
```

透明 Image 只要 `Raycast Target` 开启，也可能挡住点击。`CanvasGroup.blocksRaycasts` 可以控制整个组是否接收射线。

## 5. CanvasGroup

可以统一控制：

- `alpha`：透明度；
- `interactable`：是否可交互；
- `blocksRaycasts`：是否阻挡射线。

适合面板淡入淡出和统一禁用交互。

## 6. Layout 系统

常用组件：

- Horizontal/Vertical Layout Group；
- Grid Layout Group；
- Content Size Fitter；
- Layout Element。

复杂嵌套布局可能频繁重算。避免让多个组件相互争夺同一个 RectTransform 尺寸。

## 7. Canvas 重建与批次

一个 Canvas 中的 UI 发生变化可能触发布局或网格重建。优化思路：

- 把频繁变化和长期静态 UI 拆到不同 Canvas；
- 不要每帧修改大量布局属性；
- 列表项使用对象池；
- 减少透明层叠造成的 Overdraw；
- 合理使用图集，减少材质和纹理切换。

Canvas 也不是拆得越多越好，需要通过 Profiler 验证。

## 8. TextMeshPro

相较旧 Text，TextMeshPro 提供更好的文字质量、样式和字体图集控制。需要注意字体图集、动态字符、材质实例和多语言字符范围。

## 9. 坐标转换

屏幕坐标转换为 UI 局部坐标：

```csharp
RectTransformUtility.ScreenPointToLocalPointInRectangle(
    rectTransform,
    screenPosition,
    uiCamera,
    out Vector2 localPoint
);
```

Overlay Canvas 的相机参数通常可以传 `null`；Camera/World Space 应使用对应 UI 相机。

## 10. 高频面试题

1. Canvas 三种模式有什么区别？
2. Anchor 与 Pivot 有什么区别？
3. 怎样适配不同分辨率和刘海屏？
4. UI 为什么会点击穿透或点击不到？
5. CanvasGroup 有什么作用？
6. Canvas 为什么会重建？
7. 动态 UI 与静态 UI 为什么考虑分 Canvas？
8. 长列表怎样优化？

## 面试回答模板

> UGUI 以 Canvas 为渲染根节点，RectTransform 通过 Anchor、Pivot 和尺寸参数控制布局。分辨率适配通常使用 Canvas Scaler 配合正确锚点和安全区域。交互依赖 EventSystem、Input Module 和 GraphicRaycaster。性能方面要关注 Canvas 重建、布局重算、透明 Overdraw 和列表对象创建，动态与静态内容可合理拆分，并通过 UI Profiler 验证。

## 参考资料

- [Unity RectTransform](https://docs.unity3d.com/cn/2018.3/Manual/class-RectTransform.html)
