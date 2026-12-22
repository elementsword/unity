# Unity 架构与设计模式面试总结

## 1. 组合优于深继承

```text
Player
├── Health
├── Movement
├── WeaponController
└── Inventory
```

Unity 以 GameObject + Component 为核心，可变化能力通常拆成组件和接口。继承适合共享稳定基础行为，但层级过深会增加耦合。

## 2. 依赖方向

良好模块关系通常是：

```text
UI → 调用应用服务/展示数据
玩法系统 → 依赖接口和领域数据
基础设施 → 实现存档、资源、网络接口
```

避免所有模块互相 `Find`、直接引用和修改内部状态。

## 3. 单例模式

优点：访问方便、适合明确唯一的应用级服务。

风险：

- 隐式全局依赖；
- 初始化顺序困难；
- 测试和替换困难；
- 场景切换产生重复实例。

不是所有 Manager 都必须单例。可以通过场景入口、依赖注入或序列化引用明确提供依赖。

## 4. 观察者模式

C# `event` 常用于实现发布订阅：

```csharp
public event Action<int> HealthChanged;
```

适合血量变化通知 UI、任务和音效。需要处理取消订阅、异常传播和事件先后顺序。

## 5. 状态模式

```text
Idle → Move → Attack → Dead
```

小型状态机可用 `enum + switch`；状态逻辑复杂后，可以把每个状态封装成对象，提供 `Enter/Update/Exit`。

状态机适合角色、AI、战斗流程和 UI 页面状态。

## 6. 工厂与对象池

- Factory：隐藏对象创建细节；
- Object Pool：复用高频对象；
- 二者可以结合，由工厂从池中获取不同对象。

## 7. MVC/MVP 与 UI

UI 不应承担完整玩法规则：

```text
Model：数据和规则
View：显示与输入
Presenter/Controller：协调两者
```

实际 Unity 项目不必机械套用模式，目标是让 UI、数据与逻辑边界清晰。

## 8. ScriptableObject 架构用途

可用于共享配置、运行时集合或事件通道。但过度使用全局 ScriptableObject Event Channel 也会让依赖变得隐形，应保证命名、生命周期和调试工具清晰。

## 9. Assembly Definition

Assembly Definition 可以：

- 划分编译边界；
- 限制模块依赖方向；
- 减少部分脚本修改后的重编译范围；
- 区分 Runtime、Editor 和测试程序集。

循环依赖通常说明模块边界需要调整。

## 10. 高频面试题

1. 为什么 Unity 推荐组件组合？
2. 单例模式有什么优缺点？
3. event 与观察者模式有什么关系？
4. enum 状态机何时应该重构为状态对象？
5. 工厂与对象池有什么区别？
6. 怎样让 UI 与玩法逻辑解耦？
7. ScriptableObject 能否作为事件系统？
8. Assembly Definition 有什么价值？

## 面试回答模板

> Unity 架构通常以组件组合为基础，用接口表达能力，用事件处理一对多通知，用状态机组织互斥状态，用工厂和对象池管理创建与复用。单例只用于真正唯一且生命周期明确的服务，避免把所有依赖做成全局访问。大型项目还可以通过 Assembly Definition 固定依赖方向，并把 UI、玩法规则、数据和基础设施分层。
