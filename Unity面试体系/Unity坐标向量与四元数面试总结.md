# Unity 坐标、向量与四元数面试总结

## 1. 世界坐标与局部坐标

```csharp
transform.position;      // 世界坐标
transform.localPosition; // 相对父对象的局部坐标
```

父对象移动或旋转时，子对象世界坐标会变化，但局部坐标可以保持不变。

常用转换：

```csharp
Vector3 world = transform.TransformPoint(local);
Vector3 local = transform.InverseTransformPoint(world);

Vector3 worldDirection = transform.TransformDirection(localDirection);
```

点坐标受平移、旋转和缩放影响，方向转换不应当作位置转换。

## 2. 向量基础

```csharp
Vector3 direction = target.position - transform.position;
float distance = direction.magnitude;
Vector3 normalized = direction.normalized;
```

- `magnitude`：长度；
- `sqrMagnitude`：长度平方，比较距离时可避免开平方；
- `normalized`：长度为 1 的方向向量。

```csharp
if (direction.sqrMagnitude < range * range)
{
}
```

## 3. 点积 Dot

```csharp
float dot = Vector3.Dot(transform.forward, direction.normalized);
```

- 接近 `1`：同方向；
- 接近 `0`：接近垂直；
- 小于 `0`：大致在后方。

常用于判断前后、视野范围和投影。

## 4. 叉积 Cross

```csharp
Vector3 cross = Vector3.Cross(a, b);
```

结果垂直于 `a` 和 `b` 所在平面。常用于求法线，以及判断目标位于左侧还是右侧。

## 5. 欧拉角与四元数

欧拉角容易理解：

```csharp
transform.eulerAngles = new Vector3(0f, 90f, 0f);
```

Unity 内部旋转通常使用 Quaternion：

```csharp
transform.rotation = Quaternion.Euler(0f, 90f, 0f);
```

四元数适合组合和插值旋转，并避免直接使用欧拉角计算时常见的万向节锁问题。不要直接随意修改 Quaternion 的 `x/y/z/w`。

## 6. 朝向目标

```csharp
Vector3 direction = target.position - transform.position;
Quaternion targetRotation = Quaternion.LookRotation(direction);

transform.rotation = Quaternion.Slerp(
    transform.rotation,
    targetRotation,
    rotateSpeed * Time.deltaTime
);
```

只在水平面旋转时，可以先清除 Y 方向差值：

```csharp
direction.y = 0f;
```

## 7. Lerp 与 Slerp

- `Vector3.Lerp`：线性插值位置或数值；
- `Quaternion.Lerp`：近似旋转插值；
- `Quaternion.Slerp`：球面旋转插值，旋转表现更自然。

`Lerp(a, b, t)` 中的 `t` 通常限制在 `0~1`。反复用当前值作为起点是一种平滑趋近，不等于严格匀速运动。

匀速移动通常使用：

```csharp
transform.position = Vector3.MoveTowards(
    transform.position,
    target.position,
    speed * Time.deltaTime
);
```

## 8. deltaTime

```csharp
transform.Translate(direction * speed * Time.deltaTime);
```

`speed` 表示每秒移动距离，乘 `deltaTime` 后转换为本帧位移。物理时间步相关计算使用 `fixedDeltaTime`，暂停菜单等真实时间逻辑可使用 `unscaledDeltaTime`。

## 9. 高频面试题

1. position 和 localPosition 有什么区别？
2. TransformPoint 与 TransformDirection 有什么区别？
3. normalized、magnitude、sqrMagnitude 分别是什么？
4. 点积和叉积能解决什么问题？
5. 欧拉角与四元数有什么区别？
6. Lerp 与 MoveTowards 有什么区别？
7. 如何让对象平滑朝向目标？
8. 为什么移动通常乘 deltaTime？

## 面试回答模板

> Unity 中 position 是世界坐标，localPosition 是相对父节点的局部坐标。向量长度可以表示距离，单位向量表示方向；点积常用于判断前后与夹角，叉积用于法线和左右方向。旋转内部通常使用 Quaternion，欧拉角更适合编辑和展示。Lerp 适合插值，MoveTowards 适合按最大步长移动，按秒运动需要结合 deltaTime。

## 10. 四元数与万向节锁：专门学习笔记（未理解）

四元数 / 万向节锁的直觉讲解、已验证的数值事实、未理解点和视频链接，见 `Unity_四元数与万向节锁_学习笔记.md`（状态：未理解，2026-12-22 标记）。
