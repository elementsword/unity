# Unity Prefab 与 ScriptableObject 面试总结

## 1. Prefab 是什么

Prefab 是保存 GameObject 层级、组件和属性的可复用资源模板。场景中的 Prefab Instance 与 Prefab Asset 保持关联。

```text
Prefab Asset（模板）
├── Transform
├── Collider
└── Enemy 脚本
        ↓
场景中的多个 Prefab Instance
```

修改 Prefab Asset 后，未被覆盖的实例内容会同步变化。

## 2. Override、Apply 和 Revert

- Override：实例相对 Prefab 的局部修改；
- Apply：把实例修改应用回 Prefab Asset；
- Revert：撤销实例修改，恢复 Prefab 的值。

运行时对实例的修改不会自动写回项目中的 Prefab Asset。

## 3. Prefab Variant

Prefab Variant 类似资源数据继承：

```text
EnemyBase
├── Health = 100
└── Speed = 5

EnemyBoss Variant
├── Health = 1000（覆盖）
└── Speed = 5（继承）
```

基础 Prefab 修改后，Variant 中未覆盖的内容会更新。它不是 C# 类继承，没有虚方法和多态。

从基础 Prefab 继承的 GameObject 通常不能在 Variant 中直接删除或随意重排父子关系。常见做法是禁用该对象、调整基础 Prefab 的结构，或在确实不再需要继承时 Unpack。不要把这种资源层级限制理解成 C# 的访问权限。

## 4. Nested Prefab 与 Unpack

- Nested Prefab：一个 Prefab 内嵌套另一个 Prefab，并保持各自关联；
- `Unpack`：解除当前实例根层关联；
- `Unpack Completely`：解除嵌套层级中的全部 Prefab 关联。

解除关联后，原 Prefab 的修改不会继续同步。

## 5. ScriptableObject 是什么

ScriptableObject 是独立于 GameObject 的 Unity 数据资源，不能作为组件挂到 GameObject。

```csharp
[CreateAssetMenu(menuName = "Game/Item Data")]
public class ItemData : ScriptableObject
{
    public int id;
    public string itemName;
    public Sprite icon;
    public int price;
}
```

使用场景：

- 物品、角色和技能配置；
- 关卡和敌人配置；
- 多个 Prefab 共享的一份只读数据；
- 编辑器工具数据。

## 6. ScriptableObject 与 MonoBehaviour

| ScriptableObject | MonoBehaviour |
|---|---|
| 保存为 Project 资源 | 挂在 GameObject 上 |
| 没有 Transform | 隶属于场景对象 |
| 适合配置和共享数据 | 适合场景行为和生命周期逻辑 |
| 不能直接使用 Update | 可以使用 Unity 消息方法 |

## 7. 配置数据与运行时状态

不要随意把玩家当前血量直接写进共享配置资源：

```csharp
// 配置
public int maxHealth = 100;

// 运行时实例状态
private int currentHealth;
```

需要独立运行时副本时，可以复制数据或实例化 ScriptableObject：

```csharp
runtimeData = Instantiate(configData);
```

ScriptableObject 资源不是面向玩家存档的通用方案；正式存档通常写入 `persistentDataPath`。

## 8. 高频面试题

1. Prefab Asset 和 Instance 有什么区别？
2. Apply 与 Revert 分别做什么？
3. Prefab Variant 是否等同于 C# 继承？
4. Nested Prefab 有什么价值？
5. Unpack 后会发生什么？
6. ScriptableObject 为什么能减少重复配置数据？
7. ScriptableObject 和 MonoBehaviour 有什么区别？
8. 为什么不建议直接把共享 SO 当作运行时存档？

## 面试回答模板

> Prefab 是 GameObject 配置的资源模板，实例可以继承模板并保存 Override；Apply 把修改写回资源，Revert 撤销覆盖。Prefab Variant 可以继承基础 Prefab 的资源数据并保存差异。ScriptableObject 是不能挂到 GameObject 的独立数据资源，适合物品、技能和角色配置，让多个对象引用同一份数据。项目中应区分共享配置与每个实例的运行时状态。

## 参考资料

- [Unity Prefab 介绍](https://docs.unity3d.com/jp/current/Manual/prefabs-introduction.html)
- [Unity ScriptableObject](https://docs.unity3d.com/es/2021.1/Manual/class-ScriptableObject.html)
