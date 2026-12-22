# Unity 数据保存与配置面试总结

## 1. 配置数据与存档数据

### 配置数据

由开发者制作，例如角色基础属性、技能表和物品表。常见载体：

- ScriptableObject；
- JSON/CSV；
- 远程配置；
- 数据库导出的二进制文件。

### 存档数据

由玩家运行游戏产生，例如关卡进度、背包和设置。通常写入：

```csharp
Application.persistentDataPath
```

不要把玩家存档直接写回项目中的 ScriptableObject 资源。

## 2. PlayerPrefs

适合少量简单数据：

```csharp
PlayerPrefs.SetInt("MusicEnabled", 1);
PlayerPrefs.SetFloat("Volume", 0.8f);
PlayerPrefs.Save();
```

不适合：

- 大型结构化存档；
- 频繁写入；
- 需要防篡改的货币和付费数据；
- 复杂版本迁移。

`PlayerPrefs` 不是加密存储，适合音量、画质等普通偏好，不应保存密码、支付凭据或需要可信校验的数据。

## 3. JsonUtility

```csharp
[Serializable]
public class SaveData
{
    public int version;
    public int level;
    public List<int> unlockedItems;
}
```

```csharp
string json = JsonUtility.ToJson(data, true);
SaveData loaded = JsonUtility.FromJson<SaveData>(json);
```

JsonUtility 使用 Unity 的结构化序列化规则，功能简单、性能较好，但不直接支持普通 Dictionary、任意 JSON 树和某些多态结构。复杂需求可以使用其他 JSON 方案或设计可序列化 DTO。

## 4. 保存路径

```csharp
string path = Path.Combine(
    Application.persistentDataPath,
    "save.json"
);
```

不同平台路径不同，不应硬编码桌面绝对路径。`StreamingAssets` 通常用于随包只读初始文件，`persistentDataPath` 用于可写持久数据。在 Bundle Identifier 保持一致的常规应用更新中，系统通常会保留该目录；卸载应用、用户清除数据或平台策略仍可能删除它，因此重要数据需要备份或云端方案。

## 5. 可靠写入

建议流程：

```text
序列化到内存
→ 写入临时文件
→ 写入成功后替换正式文件
→ 保留一份上次成功备份
```

这样可以降低程序在写入中途退出导致主存档损坏的风险。保存前还应检查异常、磁盘空间和数据合法性。

## 6. 存档版本迁移

```csharp
public int version = 3;
```

加载旧存档时：

```text
读取 version
→ 按顺序执行 v1→v2、v2→v3 迁移
→ 补充新字段和默认值
→ 保存为新版本
```

不要仅因为新增字段就直接让旧存档失效。

## 7. 加密与防篡改

- 加密解决“内容不易直接读取”；
- 签名/HMAC 解决“内容是否被修改”；
- 客户端本地数据无法做到绝对可信；
- 付费货币和关键竞技数据应由服务器权威校验。

Base64 只是编码，不是加密。

## 8. 保存时机

常见时机：

- 关卡完成；
- 关键道具变化；
- 应用暂停或进入后台；
- 玩家主动保存；
- 间隔自动保存。

不要完全依赖 `OnDestroy` 或正常退出，移动端和异常关闭时不一定按预期执行。

## 9. 高频面试题

1. PlayerPrefs 适合保存什么？
2. ScriptableObject 能否作为玩家存档？
3. JsonUtility 有什么限制？
4. 为什么使用 persistentDataPath？
5. 如何避免写存档中途崩溃造成损坏？
6. 怎样兼容旧版本存档？
7. Base64 是否等于加密？
8. 哪些数据应该放到服务器？

## 面试回答模板

> 我会区分开发配置和玩家存档：共享配置可用 ScriptableObject 或配置表，运行时存档写入 persistentDataPath。少量设置可以用 PlayerPrefs，结构化进度使用带版本号的 DTO 序列化为 JSON 或二进制。保存时先写临时文件再替换并保留备份，加载时校验并执行版本迁移。客户端关键数据不能完全信任，付费和竞技数据应由服务器权威处理。

## 参考资料

- [Unity JSON 序列化](https://docs.unity3d.com/cn/current/Manual/json-serialization.html)
- [persistentDataPath](https://docs.unity3d.com/kr/current/ScriptReference/Application-persistentDataPath.html)
