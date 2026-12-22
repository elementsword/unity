# Unity 动画系统面试总结

## 1. 核心组成

- Animation Clip：关键帧动画数据；
- Animator Controller：状态机资源；
- Animator：挂载在 GameObject 上驱动动画；
- Avatar：角色骨骼映射，Humanoid 重定向常用；
- State / Transition：动画状态及切换关系。

## 2. Animator 参数

常见参数：

- `Float`：速度、方向；
- `Int`：武器编号、状态编号；
- `Bool`：是否奔跑、是否瞄准；
- `Trigger`：一次性跳跃、攻击、死亡信号。

```csharp
animator.SetFloat("Speed", speed);
animator.SetBool("Grounded", isGrounded);
animator.SetTrigger("Attack");
```

动画 Trigger 与 Collider 的 `Is Trigger` 无关。

Animator Trigger 是一次性信号参数：被有效的状态切换消费后会自动复位，但调用 `SetTrigger` 不代表一定能切换。如果当前状态没有满足条件的 Transition，信号可能暂时保留；需要主动取消时使用 `ResetTrigger`。

## 3. Transition 与 Has Exit Time

- Condition：参数满足时允许切换；
- Has Exit Time：等待当前动画播放到指定归一化时间；
- Transition Duration：过渡混合时长；
- Any State：可从多个状态进入公共状态。

受击通常希望快速响应，可以减少退出时间限制；连击和不可打断动作则需要更精细的退出窗口。

`AnimatorStateInfo.normalizedTime` 可用于判断动画播放进度：小数部分表示当前循环内的归一化进度，整数部分表示已经完成的循环次数。循环动画不能简单用 `normalizedTime >= 1` 作为永久结束条件。

## 4. Blend Tree

Blend Tree 根据参数在多个动画之间混合：

```text
Speed = 0   → Idle
Speed = 0.5 → Walk
Speed = 1   → Run
```

2D Blend Tree 常用于前后左右移动。它比为每个速度建立大量 Transition 更清晰。

## 5. Root Motion

- Root Motion：位移来自动画根节点；
- 代码驱动：动画只负责表现，移动由角色控制器或 Rigidbody 完成。

Root Motion 适合强调动画位移的动作；网络同步、精确控制和多数玩法移动通常更倾向代码驱动。也可以通过 `OnAnimatorMove` 自定义应用根运动。

## 6. Animator Layer 与 Avatar Mask

Layer 可以叠加动画：

```text
Base Layer：走路和奔跑
UpperBody Layer：开枪或挥手
```

Avatar Mask 控制某层影响哪些骨骼，例如只让攻击动画影响上半身。

## 7. Animation Event 与 StateMachineBehaviour

Animation Event 可以在时间轴某一帧调用方法，适合脚步声和特效提示。但大量依赖字符串方法名会增加维护难度。

`StateMachineBehaviour` 可以响应状态进入、更新和退出，适合与状态机紧密相关的逻辑。关键伤害判定最好由明确的战斗系统控制，而不是完全依赖动画事件。

## 8. 动画State、GameObject Active与Animator Enabled的关系

### 8.1 三者属于不同层级

```text
GameObject Active
    决定对象及其组件是否参与场景运行
        ↓
Animator Enabled
    决定Animator组件是否继续评估状态机和写入动画结果
        ↓
Animator State
    决定状态机当前是Idle、Run、Attack还是其他动画状态
```

- **GameObject Active** 是最外层总开关；
- **Animator Enabled** 是动画系统自己的开关；
- **Animator State** 不是开关，而是 Animator Controller 内部当前选中的状态节点和播放进度。

改变State不会自动改变GameObject或Animator的开关。例如进入 `Death` 状态后，角色不会自动 `SetActive(false)`；必须由代码、动画事件或其他业务逻辑处理。

### 8.2 `activeSelf` 与 `activeInHierarchy`

```csharp
gameObject.SetActive(false);

Debug.Log(gameObject.activeSelf);
Debug.Log(gameObject.activeInHierarchy);
```

- `activeSelf`：这个GameObject自身保存的开关；
- `activeInHierarchy`：综合自身和全部父物体后，在场景层级中的真实活动状态。

子物体自身可能是 `activeSelf == true`，但父物体被关闭后，它仍然是 `activeInHierarchy == false`。判断物体当前是否真正活动，应查看 `activeInHierarchy`。

### 8.3 三种组合的结果

| `activeInHierarchy` | `animator.enabled` | 实际结果 |
|---|---:|---|
| `false` | `true`或`false` | 整个GameObject分支不活动，Animator不评估，Renderer/Collider/脚本等组件也不参与正常运行 |
| `true` | `false` | GameObject和其他组件仍然运行，只有Animator停止评估；模型通常停留在最后一次写入的姿态，除非其他系统修改这些属性 |
| `true` | `true` | Animator具备评估条件，状态时间、Transition、动画事件和动画属性可以继续更新 |

可以使用：

```csharp
bool canAnimatorRun = animator.isActiveAndEnabled;
```

实际关系可近似记成：

```text
animator.isActiveAndEnabled
= gameObject.activeInHierarchy && animator.enabled
```

`SetActive(false)` 不会把Inspector中Animator组件的 `enabled` 勾选值永久改为false；它只是使组件在层级中失效。GameObject重新激活后，如果Animator原本仍勾选，就能再次运行。反过来，若代码已经执行 `animator.enabled = false`，仅重新激活GameObject不会自动把它改回true。

### 8.4 `SetActive(false)` 会发生什么

```csharp
gameObject.SetActive(false);
```

如果这次调用使 `activeInHierarchy` 从true变为false：

- GameObject上的Animator停止评估；
- Renderer、Collider、Rigidbody和MonoBehaviour等组件随对象一起失效；
- MonoBehaviour收到 `OnDisable`；
- 该GameObject上启动的协程会停止；
- Animator不再推进State时间和Transition，也不会继续产生后续动画事件。

这不是一次Animator状态切换，而是整个对象退出活动层级。因此不能把 `SetActive(false)` 等同于“切换到Disable状态”。

### 8.5 GameObject重新激活后，动画从哪里开始

Unity 2022.3中，Animator默认：

```csharp
animator.keepAnimatorStateOnDisable = false;
```

当GameObject停用时，当前Animator Controller状态会被清除；重新激活后通常从状态机的默认状态（Entry指向的橙色状态）重新初始化。

如果希望对象池对象再次启用时保留停用前的状态和已写入动画值：

```csharp
animator.keepAnimatorStateOnDisable = true;
```

注意：这个属性控制的是GameObject变为不活动时Animator Controller状态的保留，默认是false；它不影响 `AnimatorControllerPlayable`。对象池角色通常不应该盲目保留上一次Attack或Death进度，更常见的是回池时清理参数，出池时明确播放Idle。

```csharp
private static readonly int IdleHash =
    Animator.StringToHash("Idle");

private void OnEnable()
{
    animator.ResetTrigger("Attack");
    animator.Play(IdleHash, 0, 0f);
    animator.Update(0f);
}
```

### 8.6 `animator.enabled = false` 会发生什么

```csharp
animator.enabled = false;
```

它只禁用Animator组件：

- GameObject仍然活动和可见；
- 其他脚本、Collider等组件继续运行；
- Animator不再评估状态机，因此状态时间、Transition、Root Motion和动画事件不继续推进；
- Renderer仍可显示骨骼/Transform最后一次被写入的结果，所以视觉上通常像“停在当前姿势”。

`Behaviour.enabled` 只承诺禁用后不再更新，并不是一个语义明确的“重播”或“恢复”接口。若重新启用后的状态必须确定，不应猜测当前状态是否保留，应主动调用 `Animator.Play` 指定状态和归一化时间，或自行保存/恢复状态。

### 8.7 动画State如何运行

每一个Animator Layer都有自己的当前State。State中通常包含Animation Clip或Blend Tree，并保存播放进度。进入Transition时还可能同时存在当前State和下一个State，Unity对两者进行混合。

```csharp
AnimatorStateInfo current =
    animator.GetCurrentAnimatorStateInfo(0);

if (current.IsName("Base Layer.Run"))
{
    Debug.Log(current.normalizedTime);
}

if (animator.IsInTransition(0))
{
    AnimatorStateInfo next =
        animator.GetNextAnimatorStateInfo(0);
}
```

参数只是状态机的输入：

```csharp
animator.SetBool("Running", true);
animator.SetTrigger("Attack");
```

调用参数API并不等于立刻播放动画。Animator必须处于实际运行状态，并在后续评估中找到条件成立的Transition，才会切换State。

### 8.8 `OnStateExit` 不能代替 `OnDisable`

`OnStateEnter/OnStateUpdate/OnStateExit` 属于StateMachineBehaviour回调，由Animator评估状态机时触发。`OnStateExit` 表示某个状态被状态机评估到最后一帧，并不是GameObject停用的通用通知。

```text
Run → Transition → Idle
    可使用OnStateExit处理Run状态退出

gameObject.SetActive(false)
    整个Animator停止评估，应使用MonoBehaviour.OnDisable做必要清理
```

不要依赖 `OnStateExit` 清理必须释放的订阅、计时器或业务状态，因为对象可能被直接停用、销毁或因其他原因不再评估。

### 8.9 看似都在“暂停”，实际不同

| 写法 | GameObject | Animator评估 | 常见用途 |
|---|---|---|---|
| `gameObject.SetActive(false)` | 整体停用且不可见 | 停止 | 回池、隐藏并停用整个角色 |
| `animator.enabled = false` | 仍活动，其他组件继续 | 完全停止 | 暂时停用动画系统或切换到其他控制方式 |
| `animator.speed = 0f` | 仍活动 | Animator仍处于启用状态，但动画播放速度为0 | 视觉冻结；恢复时设回1 |
| `Time.timeScale = 0f` | 仍活动 | Normal模式动画时间停止；UnscaledTime仍继续 | 全局暂停游戏 |
| `animator.cullingMode` | 仍活动 | 是否因不可见而减少或停止评估取决于模式 | 屏幕外动画优化 |

所以即使 `activeInHierarchy == true` 且 `animator.enabled == true`，动画仍可能因为以下原因看起来没动：

- `animator.speed == 0`；
- `Time.timeScale == 0` 且Update Mode是Normal；
- Culling Mode在Renderer不可见时停止或减少动画工作；
- 没有绑定Runtime Animator Controller；
- 当前State本身没有Motion、Clip不循环或Transition条件未满足。

## 9. 动画性能

- 关闭不可见角色不需要的 Animator 更新；
- 合理设置 Culling Mode；
- 避免过多 Layer、IK 和复杂状态机；
- 使用参数 Hash 避免反复字符串查找：

```csharp
private static readonly int SpeedHash = Animator.StringToHash("Speed");
animator.SetFloat(SpeedHash, speed);
```

## 10. 高频面试题

1. Animation Clip、Animator 和 Controller 的区别？
2. Bool 和 Trigger 如何选择？
3. Has Exit Time 有什么作用？
4. Blend Tree 解决什么问题？
5. Root Motion 与代码移动有什么区别？
6. Animator Layer 和 Avatar Mask 如何配合？
7. Animation Event 有什么风险？
8. 怎样让上半身攻击、下半身继续跑步？
9. GameObject.SetActive(false)与Animator.enabled=false有什么区别？
10. Animator重新启用后怎样控制从原状态继续还是从Idle开始？
11. 为什么Animator已启用，动画却仍然不动？

## 面试回答模板

> Unity 动画系统通过 Animator Controller 管理 State 和 Transition，使用 Float、Bool、Int、Trigger 参数驱动状态机。Blend Tree 适合连续移动混合，Layer 和 Avatar Mask 适合分层骨骼动画。Root Motion 使用动画位移，代码驱动则更适合精确玩法控制。动画事件可用于表现通知，但核心战斗逻辑不宜完全依赖字符串事件。

## 参考资料

- [Animator 窗口](https://docs.unity3d.com/cn/current/Manual/AnimatorWindow.html)
- [Animator 参数](https://docs.unity3d.com/ja/current/Manual/AnimationParameters.html)
- [Animator.SetTrigger](https://docs.unity3d.com/ja/current/ScriptReference/Animator.SetTrigger.html)
- [GameObject.SetActive（Unity 2022.3）](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/GameObject.SetActive.html)
- [Animator.keepAnimatorStateOnDisable（Unity 2022.3）](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Animator-keepAnimatorStateOnDisable.html)
- [AnimatorCullingMode（Unity 2022.3）](https://docs.unity3d.com/cn/2022.3/ScriptReference/AnimatorCullingMode.html)
- [StateMachineBehaviour（Unity 2022.3）](https://docs.unity3d.com/cn/2022.3/Manual/StateMachineBehaviours.html)
