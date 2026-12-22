# Unity 生命周期面试文档

## 1. 一句话概括

Unity 生命周期是指 `MonoBehaviour` 从被加载、启用、逐帧运行，到禁用和销毁的过程中，由 Unity 在特定时机自动调用的一组消息方法。

最常见的执行流程可以简化为：

```text
Awake
  ↓
OnEnable
  ↓
Start
  ↓
FixedUpdate / Update / LateUpdate
  ↓
OnDisable
  ↓
OnDestroy
```

> 这只是常用主线，并不表示 `FixedUpdate`、`Update` 和 `LateUpdate` 是简单的一对一调用关系。

---

## 2. 初始化阶段

### 2.1 Awake

`Awake` 在脚本实例被加载时调用，通常在一个实例的生命周期中只调用一次。

常见用途：

- 获取自身组件并缓存引用；
- 初始化自身数据；
- 建立不依赖其他对象执行顺序的内部状态。

```csharp
public class Player : MonoBehaviour
{
    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }
}
```

注意：

- 不建议使用 `MonoBehaviour` 的构造函数完成初始化，组件由 Unity 创建和管理；
- 如果 GameObject 初始处于未激活状态，`Awake` 会推迟到该对象第一次激活时执行；
- 不要随意依赖不同 GameObject 上脚本的 `Awake` 先后顺序。

### 2.2 OnEnable

当组件进入启用且激活的状态时调用。它可以在同一个实例上执行多次。

常见用途：

- 订阅事件；
- 注册到管理器；
- 启动每次启用都需要重置的逻辑。

```csharp
private void OnEnable()
{
    player.HealthChanged += HandleHealthChanged;
}
```

以下操作都可能引发 `OnEnable`：

```csharp
gameObject.SetActive(true);
enabled = true;
```

前提是对象最终处于层级激活状态，并且组件被启用。

### 2.3 Start

`Start` 在组件第一次启用后、第一次帧更新之前调用，通常只执行一次。

常见用途：

- 使用其他对象已经在 `Awake` 中建立好的状态；
- 完成首次运行前的初始化；
- 获取场景中的外部依赖。

```csharp
private void Start()
{
    target = FindFirstObjectByType<Player>().transform;
}
```

注意：

- 组件始终未启用时，`Start` 不会执行；
- 组件禁用后再次启用，`Start` 不会再次执行；
- 运行时动态生成对象时，不能把“所有对象都先执行完 `Awake` 才执行任何 `Start`”当成永久成立的全局规则。

### 2.4 Awake 和 Start 的区别

| 对比项 | Awake | Start |
|---|---|---|
| 调用次数 | 通常一次 | 通常一次 |
| 调用时机 | 脚本实例加载、对象首次激活时 | 第一次启用后、首次帧更新前 |
| 组件未启用 | 可能执行 | 不执行，直到启用 |
| 常见用途 | 初始化自身、缓存组件 | 使用外部依赖、完成启动逻辑 |

便于记忆：

> `Awake` 管自己，`Start` 用别人。

这只是工程习惯，不是强制规则。

---

## 3. 帧更新阶段

### 3.1 FixedUpdate

`FixedUpdate` 按固定时间步参与物理循环，不与渲染帧一一对应。

适合：

- 给 `Rigidbody` 施加力；
- 修改物理速度；
- 执行需要和物理系统同步的操作。

```csharp
private Vector2 moveInput;

private void Update()
{
    moveInput = new Vector2(
        Input.GetAxisRaw("Horizontal"),
        Input.GetAxisRaw("Vertical")
    );
}

private void FixedUpdate()
{
    rb.AddForce(new Vector3(moveInput.x, 0f, moveInput.y) * moveForce);
}
```

面试重点：

- 一帧可能调用零次、一次或多次 `FixedUpdate`；
- 物理固定时间步由 `Time.fixedDeltaTime` 控制；
- 不要把只持续一帧的按键输入完全放到 `FixedUpdate` 中读取，否则可能漏掉；
- 并非所有移动都必须写在 `FixedUpdate`，关键要看是否通过物理系统驱动。

### 3.2 Update

`Update` 在组件启用时按渲染帧调用，是最常用的游戏逻辑入口。

适合：

- 读取输入；
- 普通状态判断；
- 非物理角色逻辑；
- 按帧更新计时和表现。

```csharp
private void Update()
{
    if (Input.GetKeyDown(KeyCode.Space))
    {
        Jump();
    }

    transform.Translate(Vector3.forward * speed * Time.deltaTime);
}
```

面试重点：

- 渲染帧率不固定；
- 按秒计算的持续变化通常乘 `Time.deltaTime`；
- 高频执行的方法中要避免不必要的对象查找、内存分配和复杂计算。

### 3.3 LateUpdate

`LateUpdate` 在当前帧所有普通 `Update` 执行后调用。

适合：

- 摄像机跟随；
- 在角色移动后修正位置；
- 依赖其他对象本帧更新结果的逻辑。

```csharp
private void LateUpdate()
{
    transform.position = target.position + offset;
}
```

典型场景：角色先在 `Update` 移动，摄像机再在 `LateUpdate` 跟随，可以减少相机使用旧位置造成的抖动。

### 3.4 三种更新方法对比

| 方法 | 调用节奏 | 典型用途 | 常见注意点 |
|---|---|---|---|
| `FixedUpdate` | 固定物理时间步 | Rigidbody 物理操作 | 一帧可能执行零次或多次 |
| `Update` | 每个渲染帧 | 输入、普通游戏逻辑 | 持续变化通常乘 `deltaTime` |
| `LateUpdate` | 每帧 `Update` 之后 | 相机跟随、帧末修正 | 适合读取本帧更新后的结果 |

### 3.5 父子物体的Update与LateUpdate顺序

父子层级只决定Transform继承关系，不决定MonoBehaviour事件函数的执行顺序。Unity一帧的主要阶段可以理解为：

```text
所有有效脚本的Update
    ↓
Normal模式Animator等中间更新阶段
    ↓
所有有效脚本的LateUpdate
```

不能理解为：

```text
父物体Update → 子物体Update
父物体LateUpdate → 子物体LateUpdate
```

同一阶段内，如果没有显式设置执行顺序，可能是父物体脚本先执行，也可能是子物体脚本先执行；Hierarchy中的上下顺序、父子关系和组件在Inspector中的排列顺序都不能作为保证。同一MonoBehaviour类型挂在父子两个物体上时，Unity也不提供“父实例一定先于子实例”的顺序保证。

#### Transform传播与脚本执行顺序不是一回事

父Transform发生改变时，子物体的世界位置、旋转和缩放关系会立即随层级重新计算，不需要等待子物体的Update：

```csharp
// 父物体脚本
private void Update()
{
    transform.position += Vector3.right;
}
```

但是子脚本在自己的Update中读到修改前还是修改后的父位置，取决于两个Update谁先执行：

```csharp
// 子物体脚本
private void Update()
{
    // 若此Update先于父Update，会读到父物体本帧移动前的结果。
    Debug.Log(transform.parent.position);
}

private void LateUpdate()
{
    // 所有Update已经完成，因此能读到父物体本帧Update后的结果。
    Debug.Log(transform.parent.position);
}
```

所以最常见的安排是：

```text
角色在Update移动
    ↓
摄像机在LateUpdate读取角色的新位置并跟随
```

#### 父子都在LateUpdate时仍然没有先后保证

如果父物体和子物体分别在不同脚本的LateUpdate中修改Transform，它们仍属于同一阶段，顺序默认不确定。摄像机跟随和世界空间UI朝向都写在LateUpdate时也会遇到同样问题：UI可能在摄像机本帧转动之前先计算朝向，从而使用上一帧结果。

解决方式按优先级选择：

1. 让一个协调脚本按明确顺序完成相关操作，例如先移动摄像机，再刷新UI朝向；
2. 使用不同的MonoBehaviour类型，并在 `Edit > Project Settings > Script Execution Order` 中配置相对顺序；
3. 使用 `[DefaultExecutionOrder]` 为不同脚本类型指定顺序，数值越小越先执行。

```csharp
[DefaultExecutionOrder(-100)]
public class CameraFollower : MonoBehaviour
{
    private void LateUpdate()
    {
        UpdateCamera();
    }
}

[DefaultExecutionOrder(100)]
public class WorldSpaceUIFacing : MonoBehaviour
{
    private void LateUpdate()
    {
        FaceCamera();
    }
}
```

Script Execution Order控制的是脚本**类型**的相对顺序，而且分别应用于Update、LateUpdate等事件类别；它不能用来规定同一个脚本类型在父实例和子实例之间的顺序。

#### 与Animator的关系

Animator使用Normal Update Mode时，通常在脚本Update之后、LateUpdate之前完成当帧动画评估和Transform写入。因此摄像机或挂点修正在LateUpdate中读取角色骨骼/Transform，通常能取得本帧动画后的结果。若使用Animate Physics、Unscaled Time、手动 `Animator.Update` 或Playables，自定义时序需要重新确认，不能机械套用。

---

## 4. 禁用与销毁阶段

### 4.1 OnDisable

组件退出启用状态时调用，并且可能执行多次。

常见用途：

- 取消事件订阅；
- 从管理器中注销；
- 停止只应在启用期间存在的逻辑。

```csharp
private void OnDisable()
{
    player.HealthChanged -= HandleHealthChanged;
}
```

将订阅和取消订阅配对，可以避免：

- 重复订阅；
- 已禁用对象继续响应事件；
- 发布者长期持有订阅者引用。

### 4.2 OnDestroy

Unity 销毁组件或其 GameObject 时调用，用于最终清理。

```csharp
private void OnDestroy()
{
    // 释放由该对象持有的资源或解除长期关系
}
```

注意：

- 启用中的组件被销毁时，通常先调用 `OnDisable`，再调用 `OnDestroy`；
- `OnDestroy` 只会在对象此前至少曾经处于激活状态时调用，而且它不能写成协程；
- 不要把关键存档完全依赖于 `OnDestroy`，程序异常退出时不能保证正常执行；
- 对象池通常只禁用和复用对象，因此经常触发 `OnEnable/OnDisable`，而不会频繁触发 `Awake/Start/OnDestroy`。

---

## 5. 常见状态变化对应的调用顺序

### 场景中的激活对象首次运行

```text
Awake → OnEnable → Start → Update...
```

### 禁用后重新启用

```text
OnDisable → OnEnable → Update...
```

`Awake` 和 `Start` 通常不会再次执行。

### 销毁一个正在启用的对象

```text
OnDisable → OnDestroy
```

### Instantiate 动态创建对象

对象创建并处于激活状态时，通常会立即进入：

```text
Awake → OnEnable
```

随后在第一次帧更新前执行 `Start`。

### SetActive 与 enabled

```csharp
gameObject.SetActive(false); // 禁用整个 GameObject 及其层级中的相关组件
enabled = false;             // 只禁用当前 Behaviour 组件
```

面试时需要区分：

- `activeSelf`：对象自身设置的激活状态；
- `activeInHierarchy`：考虑父节点后，对象在场景层级中的实际激活状态；
- 父对象未激活时，子对象即使 `activeSelf == true`，`activeInHierarchy` 仍然是 `false`。

---

## 6. 其他常见生命周期与回调

### 编辑器回调

- `Reset`：组件首次添加或在 Inspector 中执行 Reset 时，为字段设置编辑器默认值；
- `OnValidate`：脚本加载或 Inspector 数据变化时执行，适合校验和修正配置。

它们可能在编辑状态频繁调用，不应承担运行时核心流程，也不要在其中执行高成本或不可控的场景修改。

### 应用状态

```csharp
private void OnApplicationFocus(bool hasFocus) { }
private void OnApplicationPause(bool isPaused) { }
private void OnApplicationQuit() { }
```

常用于移动端切后台、恢复前台、暂停处理和退出前保存。

### 物理回调

```csharp
private void OnCollisionEnter(Collision collision) { }
private void OnCollisionStay(Collision collision) { }
private void OnCollisionExit(Collision collision) { }

private void OnTriggerEnter(Collider other) { }
private void OnTriggerStay(Collider other) { }
private void OnTriggerExit(Collider other) { }
```

碰撞回调属于物理系统相关回调，不应简单理解成每个 `Update` 必然调用一次。

### 渲染相关

```csharp
private void OnBecameVisible() { }
private void OnBecameInvisible() { }
private void OnRenderObject() { }
```

不同渲染管线和相机配置可能影响具体行为，除非岗位涉及渲染，否则知道其用途即可。

---

## 7. 协程和生命周期

协程不是独立线程，而是在 Unity 主线程中分阶段继续执行的方法。

```csharp
private IEnumerator AttackCooldown()
{
    yield return new WaitForSeconds(1f);
    canAttack = true;
}
```

常见 `yield`：

```csharp
yield return null;                       // 下一帧继续
yield return new WaitForSeconds(1f);     // 等待受 timeScale 影响的时间
yield return new WaitForFixedUpdate();   // 等到下一次物理更新阶段
yield return new WaitForEndOfFrame();    // 等到当前帧末尾
```

面试易错点：

- 销毁承载协程的 `MonoBehaviour` 或禁用其 GameObject，会停止该组件启动的协程；
- 仅设置 `enabled = false`，通常不会自动停止已经启动的协程；
- `WaitForSeconds` 受 `Time.timeScale` 影响，暂停时可能不会继续；
- 协程不能让 CPU 密集型计算自动转移到后台线程。

---

## 8. 脚本执行顺序

默认情况下，不应依赖两个不同脚本实例之间同类回调的执行先后。例如，不能想当然地认为 `GameManager.Awake` 一定早于 `Player.Awake`。

必须控制顺序时，可以考虑：

1. 由一个入口对象显式调用各系统的初始化方法；
2. 使用依赖注入或初始化状态检查；
3. 使用 `Project Settings > Script Execution Order`；
4. 使用 `[DefaultExecutionOrder]` 声明脚本默认顺序。

```csharp
[DefaultExecutionOrder(-100)]
public class GameBootstrap : MonoBehaviour
{
}
```

工程中优先保证依赖关系清晰，不要大量依赖人为设置的脚本执行顺序，否则项目会难以维护。

---

## 9. 常见面试问题与参考回答

### 问：Awake 和 Start 有什么区别？

参考回答：

> `Awake` 在脚本实例加载时执行，通常用于初始化自身和缓存组件；`Start` 在组件第一次启用后、第一次帧更新前执行，适合使用其他对象已经初始化好的状态。两者通常都只执行一次，但一直未启用的组件不会执行 `Start`。项目中不应该随意依赖不同对象之间的默认调用顺序。

### 问：Update 和 FixedUpdate 有什么区别？

参考回答：

> `Update` 跟随渲染帧，适合读取输入和处理普通游戏逻辑；`FixedUpdate` 跟随固定物理时间步，适合操作 Rigidbody。一帧可能执行零次、一次或多次 `FixedUpdate`，因此短暂输入通常在 `Update` 读取，再把结果交给物理循环使用。

### 问：为什么相机跟随常放在 LateUpdate？

参考回答：

> 因为 `LateUpdate` 在普通 `Update` 之后执行。角色本帧先完成移动，相机再读取角色的新位置进行跟随，可以避免相机读取上一时刻位置导致的视觉抖动。

### 问：OnEnable 和 Start 谁先执行？

参考回答：

> 第一次启用时通常是 `Awake → OnEnable → Start`。对象之后再次启用时只会重新调用 `OnEnable`，不会重新调用已经执行过的 `Awake` 和 `Start`。

### 问：为什么常在 OnEnable 订阅，在 OnDisable 取消订阅？

参考回答：

> 这样订阅关系和组件的启用状态保持一致，可以避免重复订阅，也避免禁用后的组件继续响应事件。对于发布者生命周期更长的情况，还可以防止发布者长期持有订阅者引用。

### 问：MonoBehaviour 可以使用构造函数初始化吗？

参考回答：

> 不建议。`MonoBehaviour` 实例由 Unity 引擎创建并参与序列化，构造函数不适合作为 Unity 组件的初始化入口。通常使用 `Awake` 缓存组件和初始化内部状态。

### 问：禁用脚本会停止协程吗？

参考回答：

> 只把 `MonoBehaviour.enabled` 设置为 `false`，已经启动的协程通常仍会继续；禁用 GameObject 或销毁组件会停止相关协程。需要明确控制时，应保存协程引用并调用 `StopCoroutine`，或者在 `OnDisable` 中停止。

### 问：对象池会怎样影响生命周期？

参考回答：

> 对象池通常复用对象，而不是反复 Instantiate 和 Destroy。因此 `Awake`、`Start` 通常只在第一次创建时执行，取出和归还对象时主要触发 `OnEnable` 和 `OnDisable`。每次复用需要重置的数据应放在明确的重置方法或合适的启用逻辑中。

### 问：如何保证 GameManager 比 Player 先初始化？

参考回答：

> 最可靠的方式是建立明确的启动入口并显式控制初始化，而不是依赖不同对象的 `Awake` 顺序。简单项目也可以使用 Script Execution Order 或 `[DefaultExecutionOrder]`，但大量使用会产生隐式耦合。

---

## 10. 常见错误

### 在 Update 中反复查找组件

```csharp
private void Update()
{
    GetComponent<Rigidbody>().AddForce(Vector3.forward);
}
```

更好的方式是提前缓存：

```csharp
private Rigidbody rb;

private void Awake()
{
    rb = GetComponent<Rigidbody>();
}
```

### 忘记取消事件订阅

```csharp
private void OnEnable()
{
    gameManager.GameOver += HandleGameOver;
}

private void OnDisable()
{
    gameManager.GameOver -= HandleGameOver;
}
```

### 在 FixedUpdate 读取一次性输入

`GetKeyDown`、按钮点击等短暂输入可能在两个物理步之间出现，放在 `FixedUpdate` 可能漏掉。通常在 `Update` 读取并保存状态。

### 错误理解 deltaTime

- 在 `Update` 中按秒移动，通常乘 `Time.deltaTime`；
- 在 `FixedUpdate` 中需要时间步时使用 `Time.fixedDeltaTime`；
- 给 Rigidbody 使用 `AddForce` 时不要机械地再乘一次时间，因为力的积分由物理系统处理，应根据具体 API 和 `ForceMode` 判断。

### 依赖对象之间不明确的执行顺序

如果 A 必须等待 B 初始化完成，应通过明确的初始化流程、事件或状态检查表达依赖，而不是碰巧依赖场景中对象的排列顺序。

---

## 11. 面试中的完整回答模板

> Unity 的脚本生命周期是引擎在特定阶段自动调用的一系列 `MonoBehaviour` 方法。初始化阶段通常是 `Awake、OnEnable、Start`：`Awake` 用于初始化自身和缓存组件，`OnEnable` 适合每次启用时注册事件，`Start` 在首次帧更新前完成启动逻辑。运行阶段中，`Update` 处理输入和普通游戏逻辑，`FixedUpdate` 与固定物理时间步对应，适合操作 Rigidbody，`LateUpdate` 在普通更新后执行，常用于相机跟随。组件禁用时通过 `OnDisable` 取消订阅，销毁时通过 `OnDestroy` 做最终清理。`Awake` 和 `Start` 通常只执行一次，而 `OnEnable` 和 `OnDisable` 可以执行多次。实际项目中还要注意动态创建、初始未激活对象、脚本执行顺序、协程和对象池带来的差异。

如果面试官继续追问，可以举三个实际例子：

1. 在 `Awake` 中缓存 `Rigidbody`；
2. 在 `Update` 读取输入，在 `FixedUpdate` 应用物理操作；
3. 在 `OnEnable/OnDisable` 中成对订阅和取消事件。

---

## 12. 快速复习表

| 生命周期方法 | 是否可能多次执行 | 主要用途 |
|---|---:|---|
| `Awake` | 否，单个实例通常一次 | 初始化自身、缓存组件 |
| `OnEnable` | 是 | 订阅事件、注册系统、重置启用状态 |
| `Start` | 否，单个实例通常一次 | 首次运行前初始化、使用外部依赖 |
| `FixedUpdate` | 是 | 物理操作 |
| `Update` | 是 | 输入和普通逻辑 |
| `LateUpdate` | 是 | 相机跟随、帧末修正 |
| `OnDisable` | 是 | 取消订阅、注销系统 |
| `OnDestroy` | 否 | 最终清理 |

记忆口诀：

> `Awake` 管自己，`OnEnable` 管注册，`Start` 做启动；`Update` 做逻辑，`FixedUpdate` 做物理，`LateUpdate` 做跟随；`OnDisable` 解注册，`OnDestroy` 做清理。

## 参考资料

- [MonoBehaviour.OnDestroy](https://docs.unity3d.com/ja/current/ScriptReference/MonoBehaviour.OnDestroy.html)
