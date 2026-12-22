# Unity 工程化、打包与项目经验面试总结

## 1. 项目目录与模块划分

常见划分：

```text
Assets/Game
├── Runtime
│   ├── Core
│   ├── Gameplay
│   ├── UI
│   └── Infrastructure
├── Editor
├── Tests
└── Content
```

目录不是越多越好，核心是运行时代码、Editor 代码、资源和测试边界清晰。

## 2. Assembly Definition

使用 `.asmdef` 可以：

- 建立模块编译边界；
- 限制程序集引用方向；
- 隔离 Editor 与 Runtime；
- 降低部分代码修改后的重编译范围；
- 方便测试程序集引用。

应避免程序集循环依赖和过度碎片化。

## 3. Git 与 Unity

项目通常需要提交：

- `Assets`；
- `Packages`；
- `ProjectSettings`；
- 每个资源对应的 `.meta` 文件。

通常忽略：

- `Library`；
- `Temp`；
- `Logs`；
- `obj`；
- 本地产物目录。

建议开启可见 Meta 文件并使用文本序列化，场景、Prefab 冲突仍应通过拆分场景、Prefab 和职责减少。大型二进制资源可以使用 Git LFS。

## 4. Mono 与 IL2CPP

- Mono：迭代方便，部分平台可用 JIT；
- IL2CPP：把 IL 转换为 C++ 再编译，常用于发布和 AOT 平台；
- AOT 平台对运行时代码生成、泛型实例和反射有额外限制；
- Managed Stripping 可能移除只通过反射、Lua 或序列化访问的代码，需要配置保留规则或 `link.xml`。

## 5. Development 与 Release

Development Build 便于日志、Profiler 和调试，但性能与正式包不同。发布前应：

- 在目标设备测试 Release 配置；
- 检查日志、异常和符号文件；
- 验证资源版本、渠道和 Bundle Identifier；
- 验证输入、权限、暂停恢复和网络异常；
- 检查包体、启动时间、内存和帧率。

Unity 6 使用 Build Profiles 保存不同平台和开发/发布配置；旧版本通常使用 Build Settings 和自定义构建脚本。

## 6. 平台差异

- 文件路径和大小写；
- 纹理压缩格式；
- 图形 API 和 Shader 支持；
- 移动端权限、生命周期和刘海屏；
- Web 平台线程、文件系统和网络限制；
- 手柄、触摸和键鼠输入；
- 内存、温度和电量预算。

不要只在 Editor 中验证功能。

## 7. 自动化构建

自动化流程通常包括：

```text
拉取确定版本
→ 设置版本号和渠道
→ 运行测试
→ 构建资源
→ 构建 Player
→ 上传产物和符号
→ 记录提交号与配置
```

保证产物可以追溯到代码、资源、Unity 版本和构建参数。

## 8. 项目经验回答方式

推荐结构：

```text
项目背景
→ 我的职责
→ 具体问题
→ 如何定位
→ 方案与取舍
→ 数据结果
→ 复盘改进
```

不要只说“做了背包系统”，应该说明数据结构、UI 更新方式、资源加载、性能问题和最终结果。

示例：

> 我负责背包和物品配置，使用 ScriptableObject 保存静态物品数据，运行时用 Dictionary 按 ID 查询，通过事件通知 UI。Profiler 显示全量刷新会频繁创建格子并产生 GC，于是改为格子对象池和增量刷新，在目标设备上验证峰值分配明显下降。

## 9. 高频面试题

1. Unity 项目中哪些目录应该提交 Git？
2. `.meta` 文件为什么必须提交？
3. 场景和 Prefab 冲突怎样减少？
4. asmdef 有什么价值？
5. Mono 与 IL2CPP 有什么区别？
6. 什么是代码裁剪，为什么需要 link.xml？
7. 为什么必须在目标设备测试？
8. 怎样让构建产物可追溯？
9. 如何描述项目中最难的问题？

## 面试回答模板

> Unity 工程化需要同时管理模块边界、版本控制、资源、构建和目标平台差异。代码可以通过 asmdef 划分 Runtime、Editor 和业务模块；Git 必须提交 Assets、Packages、ProjectSettings 和 meta 文件，并忽略 Library 等生成目录。发布时要理解 Mono、IL2CPP、AOT 和代码裁剪，在目标设备验证 Release 包。项目经验回答应说明职责、定位过程、方案取舍和量化结果。

## 参考资料

- [Unity Build Profiles](https://docs.unity3d.com/kr/current/Manual/build-profiles.html)
- [Unity 脚本限制](https://docs.unity3d.com/ja/current/Manual/scripting-restrictions.html)
