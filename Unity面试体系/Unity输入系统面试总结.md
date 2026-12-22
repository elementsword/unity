# Unity 输入系统面试总结

## 1. 两套输入方案

Unity 项目常见两套输入方式：

- 旧输入系统：`UnityEngine.Input`；
- 新 Input System：基于 Input Action、Binding 和设备抽象的包。

旧系统简单直接：

```csharp
if (Input.GetKeyDown(KeyCode.Space))
    Jump();
```

新 Input System 更适合键鼠、手柄、触摸和重绑定共存的项目。

## 2. Input Action 结构

```text
Action Asset
└── Action Map：Player
    ├── Move
    │   └── WASD / Gamepad Stick
    ├── Jump
    │   └── Space / Gamepad South
    └── Attack
        └── Mouse Left / Trigger
```

- Action Map：一组输入上下文，例如 Player、UI、Vehicle；
- Action：移动、跳跃、攻击等语义；
- Binding：具体按键或设备控件；
- Control Scheme：Keyboard&Mouse、Gamepad 等设备组合。

## 3. 输入阶段

Input Action 常见阶段：

- `started`：开始交互；
- `performed`：满足触发条件；
- `canceled`：输入结束或取消。

```csharp
private void OnEnable()
{
    jumpAction.action.performed += OnJump;
    jumpAction.action.Enable();
}

private void OnDisable()
{
    jumpAction.action.performed -= OnJump;
    jumpAction.action.Disable();
}
```

订阅和取消订阅应配对。

## 4. 读取连续输入

```csharp
Vector2 move = moveAction.action.ReadValue<Vector2>();
```

移动方向通常在 `Update` 或输入回调中读取；如果使用 Rigidbody，再把保存的输入交给 `FixedUpdate` 应用。

## 5. Input Buffer

跳跃、攻击等短暂输入可能早于角色可执行时机。可以保存一段时间：

```text
玩家提前按下跳跃
→ 保存输入时间
→ 角色落地且仍在缓冲时间内
→ 执行跳跃
```

这比只检查当前帧输入更有操作手感。

## 6. PlayerInput

`PlayerInput` 可以负责：

- 自动启用 Action Map；
- 按控制方案切换设备；
- 通过事件、SendMessage 或 C# 回调分发输入；
- 配合 `PlayerInputManager` 实现本地多人加入。

大型项目通常更偏向显式 C# 回调，便于重构和追踪。

## 7. UI 输入

UGUI 依赖 `EventSystem`。使用新 Input System 时，通常配置对应的 Input System UI Input Module。

切换 Player 与 UI 输入上下文时，可以切换 Action Map，避免角色在菜单打开时继续移动。

## 8. 高频面试题

1. 旧 Input 与新 Input System 有什么区别？
2. Action、Binding、Action Map 分别是什么？
3. started、performed、canceled 有什么区别？
4. 为什么短暂输入通常在 Update 中读取？
5. 怎样支持键鼠与手柄共用一套逻辑？
6. 怎样实现按键重绑定？
7. UI 打开后怎样禁用玩家输入？
8. 什么是 Input Buffer？

## 面试回答模板

> 新 Input System 用 Action 表达跳跃、移动等游戏语义，再通过 Binding 绑定到键鼠、手柄和触摸设备。Action Map 用于划分 Player、UI 等输入上下文，回调有 started、performed 和 canceled 阶段。项目中应在启用和禁用时正确注册、注销并切换输入，短暂输入还可以使用缓冲提高操作手感。

## 参考资料

- [Unity Input System](https://docs.unity3d.com/ja/current/Manual/com.unity.inputsystem.html)
