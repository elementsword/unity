using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 一个便于学习对象池基本流程的 GameObject 对象池。
///
/// 使用流程：
/// 1. Awake 时预先创建一些对象并放入池中。
/// 2. Get() 从池中取出对象；池为空时才 Instantiate。
/// 3. Release() 隐藏对象并放回池中，不执行 Destroy。
/// </summary>
public class SimpleGameObjectPool : MonoBehaviour
{
    [Header("对象池配置")]
    [SerializeField] private GameObject prefab;

    [Min(0)]
    [SerializeField] private int preloadCount = 10;

    // 保存当前没有被使用的对象。
    private readonly Queue<GameObject> availableObjects =
        new Queue<GameObject>();

    // 用于防止同一个对象被连续归还两次。
    private readonly HashSet<GameObject> objectsInPool =
        new HashSet<GameObject>();

    public int AvailableCount
    {
        get { return availableObjects.Count; }
    }

    private void Awake()
    {
        if (prefab == null)
        {
            Debug.LogError("对象池没有设置 Prefab。", this);
            return;
        }

        // 预热：游戏开始时提前创建一批对象。
        for (int i = 0; i < preloadCount; i++)
        {
            GameObject instance = CreateNewObject();
            StoreObject(instance);
        }
    }

    /// <summary>
    /// 从对象池中取得一个对象。
    /// </summary>
    public GameObject Get(Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
        {
            Debug.LogError("对象池没有设置 Prefab。", this);
            return null;
        }

        GameObject instance;

        if (availableObjects.Count > 0)
        {
            // 池中有空闲对象，直接复用。
            instance = availableObjects.Dequeue();
            objectsInPool.Remove(instance);
        }
        else
        {
            // 池中没有空闲对象时，才创建新对象。
            instance = CreateNewObject();
        }

        // 使用期间脱离对象池节点，避免对象池 Transform 移动时影响它。
        instance.transform.SetParent(null);

        // 在激活之前设置位置，避免 OnEnable 读取到上次的位置。
        instance.transform.SetPositionAndRotation(position, rotation);

        // 如果对象有生命值、速度、计时器等状态，应在这里重置。
        ResetForGet(instance);

        instance.SetActive(true);
        return instance;
    }

    /// <summary>
    /// 将使用完的对象归还到池中。
    /// </summary>
    public void Release(GameObject instance)
    {
        if (instance == null)
            return;

        if (objectsInPool.Contains(instance))
        {
            Debug.LogWarning(
                instance.name + " 已经在对象池中，不能重复归还。",
                instance
            );
            return;
        }

        // 先标记为“已经归还”，防止 OnDisable 中再次 Release。
        objectsInPool.Add(instance);

        // 清除本次使用遗留的状态。
        ResetForRelease(instance);

        // 隐藏对象，让它停止显示和执行 Update。
        instance.SetActive(false);

        // 把空闲对象收纳到对象池节点下面，方便查看 Hierarchy。
        instance.transform.SetParent(transform);

        availableObjects.Enqueue(instance);
    }

    private GameObject CreateNewObject()
    {
        GameObject instance = Instantiate(prefab, transform);
        instance.name = prefab.name + "_Pooled";
        instance.SetActive(false);
        return instance;
    }

    private void StoreObject(GameObject instance)
    {
        availableObjects.Enqueue(instance);
        objectsInPool.Add(instance);
    }

    private void ResetForGet(GameObject instance)
    {
        // 示例：可以在这里初始化对象本次使用的数据。
        // instance.GetComponent<Bullet>().Initialize(damage, speed);
    }

    private void ResetForRelease(GameObject instance)
    {
        // 示例：可以在这里清空速度、目标、计时器、粒子状态等。
        // Rigidbody body = instance.GetComponent<Rigidbody>();
        // body.velocity = Vector3.zero;
    }
}
