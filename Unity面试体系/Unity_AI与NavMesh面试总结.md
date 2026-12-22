# Unity AI 与 NavMesh 面试总结

## 1. 游戏 AI 的常见结构

```text
感知：看见、听见、受到攻击
决策：状态机、行为树、效用系统
行动：移动、攻击、播放动画
```

NavMesh 主要解决路径规划和导航，不负责完整 AI 决策。

## 2. NavMesh 核心组件

- NavMeshSurface：定义并构建可行走区域；
- NavMeshAgent：沿 NavMesh 寻路和移动；
- NavMeshObstacle：动态障碍；
- NavMeshLink：连接跳跃、门、断层等不连续区域；
- NavMeshModifier：修改特定对象的烘焙规则或区域类型。

现代 Unity 项目通常通过 AI Navigation 包使用这些高级组件。

## 3. 设置目标点

```csharp
using UnityEngine.AI;

private NavMeshAgent agent;

private void Awake()
{
    agent = GetComponent<NavMeshAgent>();
}

public void MoveTo(Vector3 target)
{
    agent.SetDestination(target);
}
```

路径计算可能需要几个帧：

```csharp
if (agent.pathPending)
    return;
```

到达判断不能只看距离，可以封装为：

```csharp
private bool HasArrived()
{
    if (agent.pathPending)
        return false;

    if (agent.pathStatus != NavMeshPathStatus.PathComplete)
        return false;

    if (agent.remainingDistance > agent.stoppingDistance)
        return false;

    return !agent.hasPath || agent.velocity.sqrMagnitude < 0.01f;
}
```

这样同时检查了路径计算状态、路径有效性、剩余距离和停止速度。实际项目还应处理 Agent 不在 NavMesh 上、目标不可达和目标持续移动等情况。

## 4. PathStatus

常见结果：

- PathComplete：完整到达；
- PathPartial：只能走到部分路径；
- PathInvalid：没有有效路径。

`SetDestination` 返回成功，只代表目标请求被接受，不等于一定存在完整路径。

## 5. NavMeshObstacle 与 Carving

Carving 可以让障碍在 NavMesh 中挖洞，使 Agent 重新规划。大量频繁移动并启用 Carving 的障碍会增加更新成本。

移动角色通常使用 Agent 的局部避障，而固定或低频移动的大障碍更适合考虑 Carving。

## 6. 状态机 AI

```text
Idle
→ Patrol
→ Chase
→ Attack
→ Return
→ Dead
```

状态通常提供：

```csharp
Enter();
Tick();
Exit();
```

感知结果决定状态切换，状态负责设置导航目标和动画参数。

## 7. 感知系统

常见组合：

- 距离平方做粗筛；
- Dot 判断目标是否在前方视野；
- Raycast 判断是否被墙遮挡；
- Trigger 维护附近候选目标集合。

大量 AI 不应每帧执行完整检测，可以分帧、降频或按距离分级。

## 8. NavMesh 与 Animator

常见方式是读取 Agent 当前模拟速度驱动 Blend Tree：

```csharp
animator.SetFloat("Speed", agent.velocity.magnitude);
```

`velocity` 读取的是经过导航和避障模拟后的当前速度；如果要读取规划希望达到的速度，可以使用只读的 `desiredVelocity`。

如果动画使用 Root Motion，需要明确由 Agent 还是动画控制位置，避免两套系统同时抢写 Transform。

## 9. 高频面试题

1. NavMesh 解决什么问题？
2. NavMeshSurface、Agent、Obstacle、Link 分别做什么？
3. SetDestination 返回 true 是否代表一定能到达？
4. pathPending 有什么意义？
5. 怎样判断 Agent 到达目标？
6. Carving 有什么成本？
7. 状态机和行为树如何选择？
8. 大量 AI 感知怎样优化？

## 面试回答模板

> NavMesh 负责在烘焙或运行时构建的可行走区域上进行路径规划，Agent 负责请求路径和移动，Obstacle/Carving 处理动态障碍，Link 连接不连续区域。完整 AI 还需要感知、决策和行动层，例如通过距离、点积和射线感知目标，用状态机决定巡逻、追击和攻击。大量 AI 应降低寻路和感知频率，并通过 Profiler 验证开销。

## 参考资料

- [Unity AI Navigation](https://docs.unity3d.com/kr/6000.0/Manual/com.unity.ai.navigation.html)
- [NavMeshAgent.SetDestination](https://docs.unity3d.com/ja/current/ScriptReference/AI.NavMeshAgent.SetDestination.html)
