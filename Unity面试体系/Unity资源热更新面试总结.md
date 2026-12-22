# Unity 资源热更新面试总结

## 1. 什么是资源热更新

资源热更新是指：不重新安装完整客户端，通过网络下载新的资源文件，让游戏使用更新后的内容。

可更新内容通常包括：

- Prefab、模型、贴图和材质；
- 动画、音频和特效；
- UI、场景和配置资源。

资源热更新不等于代码热更新。AssetBundle 主要保存资源，不能直接替换已经编译进客户端的 C# 代码。

---

## 2. 常见整体结构

```text
客户端安装包
├── Unity Player 和基础代码
├── 启动场景
├── 本地资源目录
└── 资源更新模块

CDN / 资源服务器
├── version.json       版本信息
├── catalog / manifest 资源清单
└── AssetBundles       远程资源包
```

Unity 中常见实现方式：

- 直接使用 AssetBundle，自行管理下载、依赖、缓存和卸载；
- 使用 Addressables，由系统管理地址、依赖、目录和资源句柄；
- 使用基于 AssetBundle 封装的第三方资源框架。

Addressables 是建立在 AssetBundle API 之上的高层资源管理方案。

---

## 3. 更新流程

```text
游戏启动
  ↓
读取本地版本清单
  ↓
请求服务器版本清单
  ↓
比较版本、Hash 和文件大小
  ↓
统计需要下载的文件
  ↓
下载变化的资源包
  ↓
进行 Hash / CRC 校验
  ↓
写入本地缓存并更新清单
  ↓
加载新资源进入游戏
```

更新失败时应保留旧资源，使客户端仍能正常启动，而不是直接破坏当前可用版本。

---

## 4. 版本清单

资源清单用于描述客户端需要哪些资源包。例如：

```json
{
  "version": "1.2.0",
  "files": [
    {
      "name": "ui_8ab21.bundle",
      "hash": "8ab21...",
      "size": 204800
    },
    {
      "name": "character_f19cd.bundle",
      "hash": "f19cd...",
      "size": 1048576
    }
  ]
}
```

客户端一般通过 Hash 判断文件是否变化。把 Hash 放进文件名还有这些好处：

- 避免 CDN 缓存返回旧文件；
- 新旧版本可以同时存在；
- 便于回滚；
- 避免覆盖正在使用的资源包。

---

## 5. AssetBundle 加载过程

加载分为两步：

```text
加载 AssetBundle 文件
        ↓
从 Bundle 中加载具体资源
```

```csharp
private IEnumerator LoadPrefab(string bundlePath)
{
    AssetBundleCreateRequest bundleRequest =
        AssetBundle.LoadFromFileAsync(bundlePath);

    yield return bundleRequest;

    AssetBundle bundle = bundleRequest.assetBundle;
    if (bundle == null)
        yield break;

    AssetBundleRequest assetRequest =
        bundle.LoadAssetAsync<GameObject>("Player");

    yield return assetRequest;

    GameObject prefab = assetRequest.asset as GameObject;
    Instantiate(prefab);

    bundle.Unload(false);
}
```

远程资源通常先通过 `UnityWebRequest` 下载，校验完成后保存到缓存目录，再进行加载。

---

## 6. 资源依赖

假设：

```text
player.bundle → common_material.bundle → common_texture.bundle
```

加载 `player.bundle` 之前，需要先加载其依赖包。卸载时还要确认依赖是否被其他资源使用。

常见处理方式是引用计数：

```text
加载资源 → 自身和依赖引用计数 +1
释放资源 → 自身和依赖引用计数 -1
引用计数为 0 → 允许卸载
```

如果公共资源没有单独分包，它可能被重复打入多个 Bundle，导致包体和运行内存增加。

---

## 7. 下载、校验与回滚

一个可靠的更新系统至少需要处理：

- 下载进度和剩余大小；
- 超时、重试和断网恢复；
- Hash 或 CRC 校验；
- 磁盘空间检查；
- 临时文件与完整文件分离；
- 更新失败时使用旧版本；
- CDN 地址切换；
- 强制更新与可选更新。

Hash 和 CRC 可以发现下载损坏或内容不一致，但如果攻击者能同时替换资源和清单，它们不能证明来源可信。正式环境还应使用 HTTPS，并对版本清单或关键资源做数字签名验证，且把可信公钥或校验根预置在客户端。

推荐的文件替换过程：

```text
下载到临时文件
    ↓
校验文件完整性
    ↓
校验成功后写入正式缓存
    ↓
最后更新本地版本清单
```

如果先修改清单、后下载文件，一旦下载失败，本地清单就可能指向不存在的资源。

---

## 8. 资源卸载

```csharp
bundle.Unload(false);
```

卸载 Bundle 容器，已经加载出来的资源继续存在。

```csharp
bundle.Unload(true);
```

同时卸载从 Bundle 加载的资源，仍在使用这些资源的对象可能出现资源丢失。

实际项目通常通过资源句柄或引用计数统一管理，避免：

- 资源仍在使用时被提前卸载；
- 场景切换后资源一直不释放；
- 同一资源被重复加载成多份。

Addressables 中应保存并释放加载句柄：

```csharp
Addressables.Release(handle);
```

---

## 9. 常见问题

### AssetBundle 和 Addressables 有什么区别？

> AssetBundle 是底层资源包和加载 API，需要自行管理地址、依赖、下载和生命周期；Addressables 是更高层的资源管理系统，底层通常仍构建 AssetBundle，并提供目录、依赖、缓存和句柄管理。

### 资源热更新为什么要使用 Hash？

> Hash 可以判断文件内容是否变化，也可用于完整性校验和版本化文件名，减少重复下载并支持 CDN 缓存和回滚。

### 为什么资源包需要按平台构建？

> 不同平台的纹理格式、压缩方式和序列化结果可能不同，因此 Windows、Android、iOS 等平台通常要分别构建资源包。

### 为什么会出现资源重复打包？

> 多个 Bundle 引用了同一个资源，但该公共资源没有明确分到独立 Bundle 时，它可能被复制进多个包。可以通过构建报告检查依赖，并合理划分公共资源包。

### 更新一个资源为什么可能导致多个 Bundle 变化？

> 资源之间存在依赖，修改公共资源可能影响引用它的 Bundle。分包策略、依赖关系以及构建规则都会影响增量更新大小。

### AB 包里可以更新 C# 代码吗？

> 不能把普通资源更新直接当作 C# 代码更新。AB 中的 Prefab 可以保存脚本组件数据，但对应类型和逻辑必须在客户端代码中存在。

---

## 10. 面试回答模板

> Unity 资源热更新通常使用 AssetBundle 或基于它的 Addressables。客户端启动后获取远程资源清单，与本地版本通过 Hash 进行比较，只下载新增或变化的资源包。下载完成后先校验，再原子性地更新本地缓存和版本清单。运行时还需要根据 Manifest 或 Catalog 加载依赖，并通过引用计数或 Addressables 句柄管理资源释放。完整系统还要考虑断网重试、CDN、磁盘空间、版本回滚和跨平台构建。资源热更新主要更新 Prefab、贴图、场景等内容，不能直接替换已经编译的 C# 代码。

一句话记忆：

> 资源热更新的核心是：清单比对、增量下载、完整性校验、依赖加载、缓存管理和安全回滚。

## 参考资料

- [Unity 运行时资源管理](https://docs.unity3d.com/ja/current/Manual/assets-managing-introduction.html)
- [Addressables 远程内容部署](https://docs.unity3d.com/kr/Packages/com.unity.addressables%401.21/manual/remote-content-intro.html)
- [Addressables 内容更新流程](https://docs.unity3d.com/kr/Packages/com.unity.addressables%401.21/manual/content-update-builds-overview.html)
