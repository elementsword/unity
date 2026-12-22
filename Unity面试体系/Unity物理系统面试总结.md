# Unity 物理系统面试总结

## 1. Collider 与 Rigidbody

- `Collider`：定义碰撞形状；
- `Rigidbody`：让对象拥有质量、速度、重力和受力行为。

常见组合：

```text
静态碰撞体：Collider，没有 Rigidbody
动态刚体：Collider + Rigidbody，isKinematic = false
运动学刚体：Collider + Rigidbody，isKinematic = true
```

不移动的墙和地面适合静态碰撞体；物理箱子适合动态刚体；由代码或动画驱动的门适合运动学刚体。

## 2. Collision 与 Trigger

普通碰撞使用：

```csharp
OnCollisionEnter(Collision collision)
OnCollisionStay(Collision collision)
OnCollisionExit(Collision collision)
```

Trigger 检测区域使用：

```csharp
OnTriggerEnter(Collider other)
OnTriggerStay(Collider other)
OnTriggerExit(Collider other)
```

Trigger 不产生普通物理阻挡。触发事件通常要求双方都有 Collider、至少一个开启 `Is Trigger`，并且至少一方有 Rigidbody 或其他物理体。

普通 Collision 要求双方 Collider 都不是 Trigger；常规 3D 碰撞回调中，至少一方应是非运动学 Rigidbody。静态 Collider 与静态 Collider 之间不会产生正常的动态碰撞回调。运动学组合的具体行为还要结合 Unity 的碰撞交互矩阵判断。

## 3. 物理 Trigger 与 Animator Trigger

二者只是名字相同：

- Collider Trigger：物理检测区域；
- Animator Trigger：动画状态机的一次性参数。

```csharp
private void OnTriggerEnter(Collider other)
{
    if (other.CompareTag("Player"))
        animator.SetTrigger("Open");
}
```

这里是物理 Trigger 触发代码，再由代码设置动画 Trigger。

## 4. FixedUpdate

物理系统按照 `Time.fixedDeltaTime` 的固定时间步模拟。一帧可能执行零次、一次或多次 `FixedUpdate`。

```csharp
private void Update()
{
    moveInput = Input.GetAxisRaw("Horizontal");
}

private void FixedUpdate()
{
    rb.AddForce(Vector3.right * moveInput * force);
}
```

通常在 `Update` 读取短暂输入，在 `FixedUpdate` 操作 Rigidbody。

## 5. ForceMode

| 模式 | 特点 |
|---|---|
| `Force` | 持续施力，受质量影响 |
| `Acceleration` | 持续加速度，不受质量影响 |
| `Impulse` | 瞬时冲量，受质量影响 |
| `VelocityChange` | 瞬时速度变化，不受质量影响 |

```csharp
rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
```

## 6. Raycast

射线调用一次检测一次；每帧调用可以形成实时检测。

```csharp
if (Physics.Raycast(origin, direction, out RaycastHit hit, distance, layerMask))
{
    Debug.Log(hit.collider.name);
}
```

用 LayerMask 先过滤无关层，并根据需求明确是否命中 Trigger：

```csharp
Physics.Raycast(
    origin,
    direction,
    out RaycastHit hit,
    distance,
    layerMask,
    QueryTriggerInteraction.Ignore
);
```

`QueryTriggerInteraction` 可以覆盖项目全局的 `Physics.queriesHitTriggers` 设置。

常用于枪械、地面检测、交互和 AI 视线。应设置距离和 LayerMask，避免大量无意义查询。

## 7. 高速物体穿墙

离散物理步可能让高速物体从墙前直接移动到墙后。处理方法：

- 使用合适的连续碰撞检测模式；
- 高速子弹使用 Raycast 或 SphereCast；
- 合理调整 `fixedDeltaTime`；
- 避免不必要的极端速度。

连续检测更昂贵，不应给所有对象盲目开启。

## 8. Interpolation 与移动方式

物理更新频率和渲染帧率不同，可能产生视觉抖动。Rigidbody Interpolation 可以平滑显示位置。

不要长期用 `transform.position` 强行驱动动态 Rigidbody。根据需求使用力、速度或 Rigidbody 的移动 API，并保证与物理步协调。

## 9. Layer Collision Matrix 与 Physic Material

Layer Collision Matrix 可以禁止无关层之间的碰撞，例如玩家子弹不检测玩家，从而减少物理计算。

Physic Material 控制：

- 摩擦力；
- 弹性；
- 摩擦与弹性的组合方式。

## 10. 2D 与 3D

两套物理系统可以同时存在于一个项目甚至同一场景中，但它们由不同物理引擎模拟，彼此不会直接发生碰撞或触发回调，API 也不能交叉使用：

```text
3D：Rigidbody、Collider、Physics、OnTriggerEnter
2D：Rigidbody2D、Collider2D、Physics2D、OnTriggerEnter2D
```

## 11. 高频面试题

1. Collider 和 Rigidbody 有什么区别？
2. 静态、动态和运动学碰撞体如何选择？
3. Collision 与 Trigger 有什么区别？
4. Trigger 回调需要哪些条件？
5. 为什么物理操作放在 FixedUpdate？
6. ForceMode 有哪些模式？
7. 高速物体为什么穿墙？
8. Raycast 是否一直存在？
9. Interpolation 解决什么问题？
10. 2D 和 3D 物理能否混用？

## 面试回答模板

> Unity 物理系统主要由 Collider 和 Rigidbody 组成。Collider 定义形状，Rigidbody 负责运动和受力。普通碰撞会产生实体反应，Trigger 只发送进入、停留和离开事件。物理模拟使用固定时间步，因此通常在 Update 读取输入，在 FixedUpdate 操作 Rigidbody。高速物体可以使用连续检测或射线查询，项目中还应通过 Layer Collision Matrix、合理碰撞体和 Profiler 控制物理开销。

## 参考资料

- [Unity Collider 事件](https://docs.unity3d.com/ja/2023.2/Manual/collider-interactions-other-events.html)
