# Unity 组件系统面试总结

## 1. 什么是组件系统

Unity 使用以组件为核心的设计方式：

> GameObject 是一个容器，Component 为它提供数据和能力。

例如，一个玩家对象可以由这些组件组合而成：

```text
Player（GameObject）
├── Transform        位置、旋转、缩放
├── Rigidbody        物理运动
├── CapsuleCollider  碰撞范围
├── Animator         动画控制
├── PlayerMovement   移动逻辑
└── PlayerHealth     血量逻辑
```

这种方式叫“组合”。对象需要什么能力，就添加什么组件。

---

## 2. GameObject、Component 和 MonoBehaviour

### GameObject

`GameObject` 是场景中的基本对象和组件容器，本身主要负责：

- 名称、Tag 和 Layer；
- 激活状态；
- 保存组件；
- 通过 `Transform` 组成层级关系。

每个 GameObject 都一定拥有一个 `Transform`，并且不能将它移除。

### Component

`Component` 是所有 Unity 组件的基础类型，例如：

- `Transform`；
- `Rigidbody`；
- `Collider`；
- `Camera`；
- `AudioSource`；
- `MonoBehaviour` 脚本。

组件不能脱离 GameObject 单独存在。

### MonoBehaviour

`MonoBehaviour` 是自定义 Unity 脚本常用的父类：

```csharp
public class PlayerMovement : MonoBehaviour
{
    private void Update()
    {
        // 移动逻辑
    }
}
```

继承 `MonoBehaviour` 后，脚本可以：

- 挂载到 GameObject；
- 使用 `Awake`、`Update` 等生命周期方法；
- 启动协程；
- 访问 `gameObject` 和 `transform`；
- 在 Inspector 中序列化字段。

`ScriptableObject` 不是组件，不能挂载到 GameObject，它更适合作为独立的数据资源。

---

## 3. 添加、获取和删除组件

### Inspector 添加

可以通过 Inspector 的 `Add Component` 添加组件。

### 运行时添加

```csharp
Rigidbody rb = gameObject.AddComponent<Rigidbody>();
```

### 获取当前对象的组件

```csharp
Rigidbody rb = GetComponent<Rigidbody>();
```

更安全的判断方式：

```csharp
if (TryGetComponent<Rigidbody>(out Rigidbody rb))
{
    rb.AddForce(Vector3.forward);
}
```

### 获取子对象或父对象组件

```csharp
Animator animator = GetComponentInChildren<Animator>();
Player player = GetComponentInParent<Player>();
```

### 获取多个同类组件

```csharp
Collider[] colliders = GetComponents<Collider>();
```

### 删除组件

```csharp
Destroy(rb);
```

不要使用 C# 的 `new` 创建 `MonoBehaviour`：

```csharp
// 错误用法
PlayerMovement movement = new PlayerMovement();
```

应该通过 Inspector、Prefab 或 `AddComponent<T>()` 创建。

---

## 4. 组件引用和缓存

推荐在 Inspector 中直接配置外部引用：

```csharp
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private Rigidbody rb;
}
```

也可以在 `Awake` 中获取并缓存自身组件：

```csharp
private Rigidbody rb;

private void Awake()
{
    rb = GetComponent<Rigidbody>();
}
```

不推荐在 `Update` 中反复查找：

```csharp
private void Update()
{
    // 高频重复查找，没有必要
    GetComponent<Rigidbody>().AddForce(Vector3.forward);
}
```

面试回答重点：

> `GetComponent` 并不是完全不能使用，初始化或低频调用通常没有问题；但高频使用的组件应该缓存。各种全局 `Find` 操作搜索范围更大，更不适合每帧调用。

---

## 5. 组件的启用与对象的激活

禁用整个 GameObject：

```csharp
gameObject.SetActive(false);
```

它会使该对象及其子层级中的相关组件退出实际激活状态。

只禁用当前脚本：

```csharp
enabled = false;
```

这时 GameObject 和其他组件仍然可以正常工作，但当前脚本不再接收 `Update` 等更新回调。

常见属性：

```csharp
gameObject.activeSelf;        // 自身设置的激活状态
gameObject.activeInHierarchy; // 考虑父对象后的实际激活状态
enabled;                      // 当前 Behaviour 是否启用
```

`SetActive(false)` 和 `enabled = false` 都可能触发相应脚本的 `OnDisable`，但影响范围不同。

---

## 6. 组件之间如何通信

### 直接引用

适合关系明确、耦合合理的组件：

```csharp
[SerializeField] private PlayerHealth playerHealth;
```

### GetComponent

适合同一个 GameObject 上的组件协作：

```csharp
private void Awake()
{
    playerHealth = GetComponent<PlayerHealth>();
}
```

### 接口

适合调用不同对象的相同行为：

```csharp
public interface IDamageable
{
    void TakeDamage(int damage);
}
```

```csharp
if (other.TryGetComponent<IDamageable>(out var target))
{
    target.TakeDamage(10);
}
```

攻击者不需要知道目标是敌人、木箱还是建筑，只需要知道它能够受伤。

### 事件

适合一个组件发生变化后通知多个系统：

```csharp
public event Action<int> HealthChanged;

private void SetHealth(int value)
{
    health = value;
    HealthChanged?.Invoke(health);
}
```

UI 可以订阅血量变化，而血量组件不需要直接查找 UI。

---

## 7. 组合与继承

Unity 通常更推荐组件组合，而不是建立很深的继承结构。

继承设计：

```text
Character
└── Enemy
    └── FlyingEnemy
        └── FireFlyingEnemy
```

组合设计：

```text
Enemy
├── Health
├── Movement
├── FlyingMovement
└── FireAttack
```

组合的优点：

- 功能可以独立替换；
- 组件可以复用；
- 减少深层继承带来的耦合；
- 更符合 Unity Inspector 和 Prefab 的工作方式。

继承并不是不能使用。共享稳定的基础逻辑时，可以使用抽象类或基类；可变化的游戏能力通常更适合拆成组件和接口。

---

## 8. 常用组件约束特性

### RequireComponent

声明当前脚本依赖其他组件：

```csharp
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
}
```

添加 `PlayerMovement` 时，Unity 会确保对象上存在 `Rigidbody`。

### DisallowMultipleComponent

禁止同一个 GameObject 重复添加该脚本：

```csharp
[DisallowMultipleComponent]
public class PlayerHealth : MonoBehaviour
{
}
```

这些特性可以提前表达组件依赖，减少错误配置。

---

## 9. 常见面试问题

### GameObject 和 Component 有什么区别？

> GameObject 是场景对象和组件容器，Component 为它提供数据与功能。组件不能独立存在，必须挂载到 GameObject 上。

### Component 和 MonoBehaviour 有什么区别？

> `Component` 是所有组件的基础类型，`MonoBehaviour` 是它的派生类型，主要供用户脚本继承。并不是所有组件都是自定义脚本，例如 `Transform` 和 `Rigidbody` 也是 Component。

### 为什么 Unity 推荐组合而不是深继承？

> 组合可以把移动、生命、攻击等能力拆成独立组件，便于复用、替换和配置，也能减少深层继承造成的耦合。

### GetComponent 是否耗性能？

> 它有查找成本，但正常的初始化和低频调用通常没问题。高频使用的组件引用应在 `Awake` 中缓存或通过 Inspector 配置，不应该在 `Update` 中反复查找。

### SetActive(false) 和 enabled = false 有什么区别？

> `SetActive(false)` 禁用整个 GameObject，并影响子层级的实际激活状态；`enabled = false` 通常只禁用当前脚本或对应组件，GameObject 和其他组件仍然工作。

### ScriptableObject 是组件吗？

> 不是。它不能挂载到 GameObject，通常作为独立资源保存配置或共享数据。

---

## 10. 面试回答模板

> Unity 使用组件化设计。GameObject 是场景中的对象和组件容器，Transform、Rigidbody、Collider 以及继承 MonoBehaviour 的脚本都是组件。对象需要某种能力时，可以添加对应组件，因此 Unity 通常更推荐组合而不是深层继承。组件之间可以通过 Inspector 引用、GetComponent、接口和事件进行通信。常用组件应在 Awake 中获取并缓存，避免在 Update 中反复查找。SetActive 控制整个 GameObject 的激活状态，而 enabled 通常只控制某个组件。实际项目中还可以使用 RequireComponent 表达组件依赖。

一句话记忆：

> GameObject 是容器，Component 是能力，MonoBehaviour 是可以编写生命周期逻辑的自定义组件基础类。
