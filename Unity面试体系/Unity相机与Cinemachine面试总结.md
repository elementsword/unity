# Unity 相机与 Cinemachine 面试总结

## 1. Camera 的核心作用

Camera 把场景中的三维内容投影到屏幕。常见属性包括：

- `Projection`：透视投影或正交投影；
- `Field of View`：透视相机的视野角；
- `Orthographic Size`：正交相机可见范围的一半高度；
- `Near/Far Clipping Plane`：近、远裁剪面；
- `Culling Mask`：相机渲染哪些 Layer；
- `Viewport Rect`：相机画面在屏幕中的区域；
- `Target Texture`：把结果渲染到 RenderTexture。

透视相机有近大远小，常用于 3D；正交相机没有透视缩放，常用于 2D、地图和部分策略游戏。

## 2. 坐标转换

常见 API：

```csharp
Vector3 screenPos = camera.WorldToScreenPoint(worldPos);
Vector3 worldPos = camera.ScreenToWorldPoint(screenPos);
Ray ray = camera.ScreenPointToRay(Input.mousePosition);
```

- `WorldToScreenPoint`：世界坐标转屏幕像素坐标；
- `ScreenToWorldPoint`：屏幕坐标转世界坐标，传入的 `z` 表示距离相机的深度；
- `ScreenPointToRay`：从屏幕点生成世界空间射线，常用于点击选取。

`WorldToViewportPoint` 返回归一化视口坐标，左下角约为 `(0,0)`，右上角约为 `(1,1)`。判断目标是否在画面内时，除了检查 `x/y` 范围，还要确认返回值的 `z > 0`，否则目标可能实际位于相机后方。

## 3. 相机跟随为什么常放在 LateUpdate

角色通常在 `Update` 中移动。如果相机也在 `Update` 跟随，执行顺序不明确时可能读取到角色移动前的位置。放在 `LateUpdate` 可以先让角色完成本帧普通更新，再修正相机：

```csharp
private void LateUpdate()
{
    Vector3 targetPosition = target.position + offset;
    float t = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);

    transform.position = Vector3.Lerp(
        transform.position,
        targetPosition,
        t
    );
}
```

这里用指数形式计算插值系数，使平滑速度在不同帧率下更稳定。若要求严格匀速，应改用 `MoveTowards`；若希望带速度状态的平滑跟随，可以使用 `SmoothDamp`。

但 `LateUpdate` 不是所有抖动的万能解法。如果目标由 Rigidbody 在固定物理时间步移动，还要考虑 Rigidbody Interpolation、正确的移动 API，以及相机更新模式是否与目标一致。

## 4. 摄像机平滑与抖动

常见原因：

- 目标在 `FixedUpdate` 变化，相机按渲染帧读取离散位置；
- 角色和相机更新顺序不匹配；
- 同时由动画、物理和脚本修改 Transform；
- 平滑算法没有使用正确的时间参数；
- 像素风项目出现亚像素移动。

常见处理：

- 物理角色启用合适的 Rigidbody Interpolation；
- 明确谁拥有角色和相机的位置控制权；
- 在 `LateUpdate` 或 Cinemachine 对应更新阶段跟随；
- 使用 `SmoothDamp`、阻尼或弹簧模型；
- 像素风使用 Pixel Perfect Camera 或像素对齐策略。

## 5. Cinemachine 的核心概念

Cinemachine 负责计算相机应该在哪里、看向哪里以及如何切换。实际画面仍由真实 Unity Camera 渲染。

常见概念：

- Cinemachine Brain：把计算结果应用到真实 Camera；
- Cinemachine Camera：描述跟随目标、观察目标和镜头参数；
- Priority：多个候选镜头中决定当前激活者；
- Blend：镜头切换时的位置、旋转和参数过渡；
- Follow / Look At：跟随目标与观察目标；
- Noise / Impulse：镜头噪声和受击震动。

Cinemachine 2 与 3 的组件名称和 Inspector 有差异，面试时重点说明概念，不要把某一版本的面板名称当成通用规则。

## 6. 多相机与渲染成本

常见用途：

- 主相机与小地图；
- 武器或角色展示相机；
- 分屏；
- RenderTexture 监控画面。

每多一台实际渲染的 Camera，都可能再次执行剔除和渲染。URP 的 Camera Stacking、不同管线中的相机叠加行为也不同，应按当前渲染管线配置并用 Profiler、Frame Debugger 验证。

优化点：

- 使用 Culling Mask 排除无关 Layer；
- 控制小地图和 RenderTexture 的分辨率、更新频率；
- 避免没有必要的全屏后处理和重复阴影；
- 不要误以为 Cinemachine 的多个候选镜头等于多次场景渲染。

## 7. 高频面试题

1. 透视相机与正交相机有什么区别？
2. FOV 与 Orthographic Size 分别控制什么？
3. `ScreenToWorldPoint` 为什么需要深度值？
4. 如何实现鼠标点击选中 3D 物体？
5. 相机跟随为什么常放在 `LateUpdate`？
6. 物理角色的相机为什么仍可能抖动？
7. Cinemachine Brain 与 Cinemachine Camera 分别做什么？
8. 多相机为什么会增加渲染成本？

## 面试回答模板

> Unity Camera 负责把世界投影到屏幕，常见配置包括投影模式、FOV、裁剪面、Culling Mask 和 Viewport。点击选取通常用 ScreenPointToRay 配合物理查询，相机跟随常放在 LateUpdate，确保角色先完成本帧移动；物理角色还要结合插值和正确更新阶段解决抖动。Cinemachine 在真实 Camera 之上计算镜头跟随、观察、阻尼和混合，Brain 把结果应用到相机。多台真实 Camera 可能重复剔除和渲染，需要控制层、分辨率和更新频率。

## 参考资料

- [Unity Camera](https://docs.unity3d.com/cn/6000.0/Manual/class-Camera.html)
- [Unity 当前 Cinemachine 包说明](https://docs.unity3d.com/ja/current/Manual/com.unity.cinemachine.html)
