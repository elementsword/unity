# Unity 四元数与万向节锁（学习笔记）

> **状态：未理解（2026-12-22 用户标记）**
> 结论会用了、面试话术能背；但“为什么 x=90° 时 y=+10° 等价于 z=−10°”的直觉仍未想通。下次回来看这一篇。

## 1. 为什么记这一篇

讲四元数时卡在万向节锁的直觉上，反复解释没听懂。这里把**已经验证的事实、还没想通的地方、别人讲得清楚的链接**都存下来，避免以后重复绕。

## 2. 一句话结论（面试够用）

> 欧拉角是三个角度依次旋转，某个角度到 ±90° 时会退化（两个角度效果相同、丢一个自由度），叫万向节锁；四元数没有这个问题，Unity 内部用四元数存旋转，可相乘组合、可用 Slerp 插值。

### 面试只答这三句

1. 欧拉角：直观，适合填 Inspector；有万向节锁，不适合插值/连续旋转。
2. 四元数：内部存旋转用；无万向节锁；能 `q1 * q2` 组合；能 `Slerp` 平滑转向。
3. 平时：`Quaternion.Euler` 创朝向，`Quaternion.LookRotation` 看向目标，`Quaternion.Slerp` 平滑转向。

## 3. 已经会用 / 已验证的代码

```csharp
// 朝向目标
Vector3 dir = target.position - transform.position;
Quaternion look = Quaternion.LookRotation(dir);

// 平滑转向（球面插值、走最短弧）
transform.rotation = Quaternion.Slerp(transform.rotation, look, 5f * Time.deltaTime);

// 用欧拉角创一个朝向
transform.rotation = Quaternion.Euler(0f, 90f, 0f);

// 绕某根轴转
Quaternion q = Quaternion.AngleAxis(90f, Vector3.up);
```

**不要做的事**

```csharp
q.x = 10f;                                     // 不要直接改四元数分量
transform.eulerAngles = Vector3.Lerp(a, b, t); // 不要 Lerp 欧拉角（359→1 会绕圈）
if (a == b) { }                                // 不要用 == 比较四元数，用 Quaternion.Angle
```

### Unity 约定（官方手册）

- 欧拉角是**外旋**：绕固定的世界轴，按 **Z → X → Y** 依次转；
- 四元数是内部存储格式；
- 两个轴平行时出现万向锁；
- 官方链接：<https://docs.unity3d.com/cn/current/Manual/QuaternionAndEulerRotationsInUnity.html>

## 4. 已验证的数值事实（Unity 约定，Z→X→Y）

用旋转矩阵算过、也在 Unity 里可复现：

| 事实 | 数值 |
|---|---|
| 绕 X 转 90°：前方 +Z 变成朝下 −Y | `Rx(90°)·Z = (0,−1,0)` |
| 绕 X 转 90°：上 +Y 变成前方 +Z | `Rx(90°)·Y = (0,0,1)` |
| x=90 时只有 `y−z` 有意义 | `Ry(30°)·Rx(90°)·Rz(10°) == Ry(20°)·Rx(90°)` |
| 两个 Euler 写法结果相同 | `Euler(90,10,0) == Euler(90,0,−10)` |
| y、z 同时 +10 朝向不变 | `Euler(90,10,10) == Euler(90,0,0)` |
| 退化点附近角度会跳变 | 从 `Euler(90,0,0)` 绕世界 Z 转 1° → 欧拉角变成 `(89,90,90)` |

验证代码：

```csharp
Debug.Log(Quaternion.Angle(
    Quaternion.Euler(90f, 10f, 0f),
    Quaternion.Euler(90f, 0f, -10f)));        // 0

Debug.Log(Quaternion.Angle(
    Quaternion.Euler(90f, 10f, 10f),
    Quaternion.Euler(90f, 0f, 0f)));          // 0
```

## 5. 还没想通的地方（未理解）

- 为什么“把笔立起来之后绕竖直轴转 10°”和“立起来之前绕笔杆滚 −10°”是同一个最终姿态；
- “自旋（绕自身长轴）”和“像直升机/转盘那样绕竖直轴”在笔竖直时为什么是同一件事；
- 外旋描述下“轴对齐”到底该怎么想象；
- 四元数为什么没有奇点（四维单位球面 S³ 那句话目前只是记下来的说法）。

## 6. 解释尝试的记录（都给过，但没让人想通）

| 说法 | 要点 |
|---|---|
| 三个环 / 陀螺仪（内旋） | 中间环转 90° 时，里外两环转轴重合 → 两个角度干同一件事 |
| 飞机 / 笔（内旋） | 机头朝上时，yaw 和 roll 都是绕竖直轴打转 |
| 外旋（Unity 官方） | 三根世界轴固定；x=90° 把 Z 方向转到 −Y；第 1 次绕 Z 的旋转等价于绕 −Y 转，与第 3 次绕 Y 重合成 `y−z` |
| 地球经纬度 | 北极点上经度无意义；四元数像用三维球面点表示，没“极点” |
| 唱片机 + 手搓笔 | 笔竖直时，转盘带着转 = 手搓笔杆 = 自旋 |

## 7. 推荐先看别人怎么讲

- ✅ **Unity 官方手册中文：Unity 中的旋转和方向**（最权威、最短）
  <https://docs.unity3d.com/cn/current/Manual/QuaternionAndEulerRotationsInUnity.html>
- 🎬 **B站：无伤理解欧拉角中的“万向死锁”现象**（动画，几分钟）
  <https://www.bilibili.com/video/BV1Nr4y1j7kn/>
- 🎬 **B站：3Blue1Brown · 四元数的可视化**（四元数为什么是 4 个数）
  <https://www.bilibili.com/video/BV1SW411y7W1/>
- 📄 **Xsens 中文：理解万向锁 Gimbal Lock 及其如何避免**
  <https://base.xsens.com/article?article=Understanding-Gimbal-Lock-and-how-to-prevent-it&lang=zh_CN>
- 📄 **腾讯云：Unity 四元数**
  <https://cloud.tencent.cn/developer/article/1381414>

## 8. 下次复习做这三件事

1. 在 Unity 里跑上面的 `Quaternion.Angle` 验证，看到 0 为止；
2. 看一遍 B站“无伤理解万向死锁”视频；
3. 只要能不看资料说出“面试三句话”和“x=90° 时 y 与 z 合成一个数”，这一条就算过关——不需要会推导。

## 9. 不需要学的内容（先放着）

- 四元数乘法的 16 次乘法公式、`i²=j²=k²=ijk=−1`；
- θ/2 的推导、四元数到旋转矩阵的公式；
- Slerp 的数学公式。
