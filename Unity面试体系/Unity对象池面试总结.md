# Unity 对象池面试总结

## 1. 什么是对象池

对象池是一种复用对象的设计模式：对象暂时不用时不立即销毁，而是将它禁用并保存起来，下次再次使用。

它主要用于减少频繁执行以下操作产生的 CPU 和内存管理开销：

```csharp
Instantiate(prefab);
Destroy(gameObject);
```

适合池化的对象包括：

- 子弹、敌人和掉落物；
- 粒子特效、音效对象；
- 伤害数字和提示文字；
- UI 列表项；
- 其他需要频繁创建和销毁的同类对象。

---

## 2. 对象池工作流程

```text
游戏需要子弹
    ↓
对象池里有空闲子弹吗？
    ├── 有：取出并激活
    └── 没有：Instantiate 新子弹
    ↓
设置位置、旋转和初始状态
    ↓
子弹参与游戏逻辑
    ↓
碰撞、超时或飞出范围
    ↓
重置状态并 SetActive(false)
    ↓
放回对象池等待复用
```

对象池通常有两个核心操作：

```csharp
T item = pool.Get();  // 取出对象
pool.Release(item);   // 归还对象
```

池中没有空闲对象时，`Get()` 通常创建新对象；空闲对象过多、超过池容量时，`Release()` 可以真正销毁多余对象。

---

## 3. Unity 自带 ObjectPool

较新的 Unity 版本提供了：

```csharp
using UnityEngine.Pool;
```

常用类型：

```csharp
ObjectPool<T>
IObjectPool<T>
```

基本构造形式：

```csharp
pool = new ObjectPool<Bullet>(
    createFunc: CreateBullet,
    actionOnGet: OnGetBullet,
    actionOnRelease: OnReleaseBullet,
    actionOnDestroy: OnDestroyBullet,
    collectionCheck: true,
    defaultCapacity: 20,
    maxSize: 100
);
```

各参数作用：

| 参数 | 作用 |
|---|---|
| `createFunc` | 池中没有空闲对象时创建新对象 |
| `actionOnGet` | 对象被取出时执行 |
| `actionOnRelease` | 对象被归还时执行 |
| `actionOnDestroy` | 对象池已满时销毁多余对象 |
| `collectionCheck` | 检查同一对象是否被重复归还 |
| `defaultCapacity` | 内部容器的初始容量，不代表立即创建对象 |
| `maxSize` | 对象池最多保留的空闲对象数量 |

`ObjectPool<T>` 不是线程安全容器；而且绝大多数 `GameObject` API 只能在 Unity 主线程使用，所以常规对象池操作应放在主线程。

---

## 4. 子弹对象池示例

### BulletPool.cs

```csharp
using UnityEngine;
using UnityEngine.Pool;

public class BulletPool : MonoBehaviour
{
    [SerializeField] private Bullet bulletPrefab;

    private ObjectPool<Bullet> pool;

    private void Awake()
    {
        pool = new ObjectPool<Bullet>(
            createFunc: CreateBullet,
            actionOnGet: OnGetBullet,
            actionOnRelease: OnReleaseBullet,
            actionOnDestroy: OnDestroyBullet,
            collectionCheck: true,
            defaultCapacity: 20,
            maxSize: 100
        );
    }

    private Bullet CreateBullet()
    {
        Bullet bullet = Instantiate(bulletPrefab, transform);

        bullet.Initialize(pool);
        bullet.gameObject.SetActive(false);

        return bullet;
    }

    private void OnGetBullet(Bullet bullet)
    {
        // 具体的位置和激活操作由 Spawn 设置
    }

    private void OnReleaseBullet(Bullet bullet)
    {
        bullet.Deactivate();
        bullet.transform.SetParent(transform);
    }

    private void OnDestroyBullet(Bullet bullet)
    {
        Destroy(bullet.gameObject);
    }

    public Bullet Spawn(Vector3 position, Quaternion rotation)
    {
        Bullet bullet = pool.Get();
        bullet.Activate(position, rotation);

        return bullet;
    }
}
```

### Bullet.cs

```csharp
using UnityEngine;
using UnityEngine.Pool;

public class Bullet : MonoBehaviour
{
    private IObjectPool<Bullet> ownerPool;
    private bool hasReturned;

    public void Initialize(IObjectPool<Bullet> pool)
    {
        ownerPool = pool;
    }

    public void Activate(Vector3 position, Quaternion rotation)
    {
        hasReturned = false;

        transform.SetPositionAndRotation(position, rotation);

        // 在这里重置速度、存活时间和伤害等状态
        gameObject.SetActive(true);
    }

    public void ReturnToPool()
    {
        // 防止碰撞和超时在同一帧重复归还
        if (hasReturned)
            return;

        hasReturned = true;
        ownerPool.Release(this);
    }

    public void Deactivate()
    {
        StopAllCoroutines();
        gameObject.SetActive(false);
    }

    private void OnCollisionEnter(Collision collision)
    {
        ReturnToPool();
    }
}
```

生成子弹：

```csharp
Bullet bullet = bulletPool.Spawn(
    firePoint.position,
    firePoint.rotation
);
```

使用完毕后不再执行：

```csharp
Destroy(gameObject);
```

而是执行：

```csharp
ReturnToPool();
```

---

## 5. 为什么不能重复 Release

错误示例：

```csharp
pool.Release(bullet);
pool.Release(bullet);
```

一个对象被重复归还后，内部容器可能保存两份相同引用。之后连续调用两次 `Get()`，就可能把同一个对象同时交给两个使用者。

典型原因包括：

```text
子弹发生碰撞 → Release
同一帧存活时间结束 → 再次 Release
```

解决方法：

1. 开发阶段开启 `collectionCheck`；
2. 对象内部保存 `hasReturned` 状态；
3. 归还后立即停止相关计时器、协程和碰撞逻辑；
4. 只允许统一入口调用 `Release`。

```csharp
public void ReturnToPool()
{
    if (hasReturned)
        return;

    hasReturned = true;
    ownerPool.Release(this);
}
```

---

## 6. 复用对象时必须重置状态

池中对象没有重新创建，以前的数据仍然存在。每次取出或归还时应检查：

- `Transform` 的位置、旋转和缩放；
- Rigidbody 的线速度和角速度；
- 血量、伤害、目标和阵营；
- 动画和粒子状态；
- 存活计时器；
- 协程；
- 事件订阅；
- 碰撞器和拖尾效果。

生命周期需要根据 Prefab 根对象的初始激活状态理解。如果实例化的是激活 Prefab，随后立即禁用，可能出现：

```text
第一次创建：Awake → OnEnable → SetActive(false) → OnDisable
第一次真正参与帧更新：OnEnable → Start
归还对象池：OnDisable
再次取出：OnEnable
```

`Start` 会等到脚本启用并即将首次参与帧更新时才执行，所以“刚实例化就禁用”的对象可能先收到 `OnDisable`，之后才收到 `Start`。`Awake` 和 `Start` 通常只执行一次，因此每次复用都需要重置的逻辑不能只写在 `Start` 中。

如果 Prefab 根对象本来就是未激活状态，`Awake/OnEnable` 会推迟到对象第一次激活。无论采用哪种方式，依赖池引用的逻辑都应在明确的 `Initialize`、`OnSpawn` 阶段完成，不要无条件假设创建时已经执行过某个生命周期方法。

可以设计明确的接口：

```csharp
public interface IPoolable
{
    void OnSpawn();
    void OnDespawn();
}
```

这样取出时调用 `OnSpawn`，归还时调用 `OnDespawn`，职责会比把所有逻辑堆进 `OnEnable/OnDisable` 更清晰。

---

## 7. 常见错误

### 在 OnDisable 中调用 Release

```csharp
private void OnDisable()
{
    pool.Release(this);
}
```

`Release` 的回调通常又会执行 `SetActive(false)`，可能再次触发 `OnDisable`，形成递归或重复归还。应该由碰撞、超时或管理器明确调用归还方法。

### 对象池容量越大越好

池中对象虽然未激活，但仍然占用内存。池容量应根据同一时刻的最大使用数量和 Profiler 数据设置。

### 所有对象都使用对象池

只创建一两次、长期存在或种类非常分散的对象，使用对象池可能增加代码复杂度，却没有明显收益。

### 归还时没有清理状态

可能出现旧速度、旧目标、重复事件订阅、协程继续执行等问题。

---

## 8. 常见面试问题

### 对象池解决什么问题？

> 它通过复用对象减少频繁 Instantiate 和 Destroy 带来的 CPU、内存分配和 GC 压力。

### Get 和 Release 分别做什么？

> `Get` 从池中取出空闲对象，池为空时创建新对象；`Release` 重置并归还对象，空闲对象超过最大容量时可以销毁多余对象。

### 对象池是否完全不产生 GC？

> 不是。对象池只能减少特定对象的重复创建和销毁，业务代码中的字符串、集合、闭包及其他临时对象仍然可能产生 GC。

### 为什么需要 collectionCheck？

> 它可以在开发阶段检查对象是否已经存在于池中，帮助发现重复 Release。正式逻辑仍应保证每个对象只归还一次。

### 为什么对象池对象需要重置？

> 因为复用不会重新执行完整创建流程，对象会保留上一次使用的速度、血量、动画和订阅等状态。

### 什么时候不适合对象池？

> 创建频率很低、对象长期存在，或者池会保留大量昂贵资源时，不一定值得使用。应该先通过 Profiler 确认创建销毁确实构成问题。

---

## 9. 面试回答模板

> Unity 对象池通过复用对象代替频繁的 Instantiate 和 Destroy，适合子弹、特效和敌人等高频重复对象。使用时通过 Get 取出对象，重置状态并激活；使用结束后通过 Release 停止逻辑、重置状态、禁用并归还。Unity 提供 `UnityEngine.Pool.ObjectPool<T>`，可以配置创建、取出、归还和销毁回调。对象池的重点不是只做 SetActive，而是正确管理对象状态、最大容量和生命周期，同时必须避免同一个对象被重复 Release。

一句话记忆：

> `Get` 取对象，`Release` 还对象；对象可以复用，但状态必须重置，而且只能归还一次。

## 参考资料

- [Unity ObjectPool<T> API](https://docs.unity3d.com/ja/6000.0/ScriptReference/Pool.ObjectPool_1.html)
- [Unity ObjectPool.Release API](https://docs.unity3d.com/ja/6000.0/ScriptReference/Pool.ObjectPool_1.Release.html)
- [Unity Learn：Object Pooling](https://learn.unity.com/tutorial/introduction-to-object-pooling)
