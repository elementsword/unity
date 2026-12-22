# Unity 场景与资源加载面试总结

## 1. 同步与异步场景加载

同步加载：

```csharp
SceneManager.LoadScene("Game");
```

会在加载期间阻塞主流程，较大场景可能造成明显卡顿。

异步加载：

```csharp
AsyncOperation operation =
    SceneManager.LoadSceneAsync("Game");

yield return operation;
```

适合加载界面、进度提示和更平滑的场景切换。

## 2. Single 与 Additive

- `LoadSceneMode.Single`：替换当前场景；
- `LoadSceneMode.Additive`：保留当前场景并额外加载新场景。

Additive 常用于：

- 常驻管理场景 + 关卡场景；
- 大世界分块；
- 独立灯光或 UI 场景；
- 多场景协作编辑。

加载多个场景时要理解 Active Scene：新创建对象默认进入活动场景，灯光和场景环境也可能依赖活动场景设置。

## 3. 加载进度 0.9

使用：

```csharp
operation.allowSceneActivation = false;
```

时，传统场景异步加载的 `progress` 通常推进到约 `0.9` 后等待激活。UI 可以把 `progress / 0.9f` 映射到 `0~1`，准备完成后再允许激活。

## 4. DontDestroyOnLoad

```csharp
DontDestroyOnLoad(gameObject);
```

用于跨场景保留对象。常见问题是重复进入启动场景时产生多个管理器，应配合唯一性检查。

`DontDestroyOnLoad` 应用于根 GameObject（或根对象上的组件）；Unity 会连同完整子层级一起保留。场景事件订阅和指向旧场景对象的引用仍要正确清理。

## 5. 常见资源位置

### Resources

调用简单，但目录内资源会进入 Player，地址和依赖管理能力有限。适合少量固定资源，不适合大型动态资源系统。

### StreamingAssets

文件按原始形式随安装包发布，运行时通常只读。不同平台的访问方式可能不同。

### persistentDataPath

可写、跨运行保留，适合存档、下载资源和缓存。

### AssetBundle / Addressables

适合按需加载、远程内容和资源更新。Addressables 在 AssetBundle 之上管理地址、依赖、目录、缓存和加载句柄。

## 6. 加载与释放必须配对

加载资源后应根据系统保存句柄或引用：

```csharp
var handle = Addressables.LoadAssetAsync<GameObject>(address);
yield return handle;

Addressables.Release(handle);
```

释放过早会导致资源丢失，长期不释放会造成内存增长。场景卸载也不代表所有动态资源和静态引用一定自动消失。

## 7. 异步加载不等于没有主线程成本

文件读取和解压可以异步处理，但资源反序列化、对象实例化和激活仍可能产生主线程峰值。大量对象应分帧创建，资源包和场景结构也需要合理划分。

## 8. 高频面试题

1. LoadScene 与 LoadSceneAsync 有什么区别？
2. Single 与 Additive 如何选择？
3. 为什么异步进度可能停在 0.9？
4. DontDestroyOnLoad 有什么常见问题？
5. Resources、StreamingAssets、persistentDataPath 有什么区别？
6. AssetBundle 与 Addressables 的关系？
7. 为什么场景卸载后内存没有立刻下降？
8. 资源句柄为什么需要释放？

## 面试回答模板

> Unity 场景可以同步或异步加载，较大场景通常使用 LoadSceneAsync。Single 会替换当前场景，Additive 用于常驻系统、大世界分块和多场景组合。Resources 适合少量固定资源，StreamingAssets 用于随包原始文件，persistentDataPath 用于可写存档和下载内容，动态资源通常交给 AssetBundle 或 Addressables。加载系统必须同时设计依赖、句柄、卸载和主线程峰值管理。

## 参考资料

- [SceneManager.LoadSceneAsync](https://docs.unity3d.com/ja/current/ScriptReference/SceneManagement.SceneManager.LoadSceneAsync.html)
- [LoadSceneMode.Additive](https://docs.unity3d.com/6000.1/Documentation/ScriptReference/SceneManagement.LoadSceneMode.Additive.html)
