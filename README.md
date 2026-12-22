# Unity 学习资料索引

本目录以 Unity 2022 LTS 为主要学习和面试复习基准。

## 主要入口

- [Unity 学习记录](./Unity学习记录.md)：已经学过的知识、需要复习的内容和后续计划。
- [Unity 面试知识体系总目录](./Unity面试体系/Unity面试知识体系总目录.md)：按专题整理的 Unity 面试文档。
- [Unity 开发岗经典算法题清单](./Unity算法题/Unity开发岗经典算法题清单.md)：游戏开发常见算法与复习顺序。
- [Unity 示例索引](./Unity示例/README.md)：对象池、UGUI 和 xLua 示例代码。

## 目录说明

```text
unity/
├─ README.md                 总索引
├─ Unity学习记录.md          学习进度与复习清单
├─ Unity面试体系/            Unity 面试专题文档与归档包
├─ Unity算法题/              BFS、Dijkstra、A* 等算法资料
├─ Unity示例/                可以直接阅读或放入项目的示例代码
│  ├─ 对象池/
│  ├─ 编辑器工具/
│  └─ UGUI/
│     ├─ 基础控件/
│     └─ xLua案例/
└─ 临时验证/                 编译或代码验证产生的临时工程
```

## 使用建议

1. 平时学习先更新 `Unity学习记录.md`。
2. 面试复习从知识体系总目录进入，按专题阅读。
3. 需要查看实现时进入 `Unity示例` 或 `Unity算法题`。
4. `临时验证` 不是核心学习资料，可以在后续确认无用后单独清理。

## 学习资料同步

每次更新本目录中的Unity核心学习资料后，同时同步到Chaos Kitchen项目中的：

```text
D:\unity\chaos kitchen-2026-08-28-09-53-39\Assets\学习记录
```

同步范围包括总索引、学习记录、客户端笔试文档、面试体系、算法题和示例。为避免Unity自动编译学习资料里的示例源码，目标端的 `.cs`、`.cpp`、`.lua` 文件增加 `.txt` 后缀，内容不变。`临时验证`和`test.cs`不属于核心资料，不同步。

手动同步命令：

```powershell
powershell -ExecutionPolicy Bypass -File D:\deepseek\unity\同步Unity学习资料.ps1
```
