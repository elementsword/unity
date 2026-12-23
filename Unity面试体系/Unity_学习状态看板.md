# Unity 学习状态看板（2026-12-23）

> 一页看清：哪些学了、哪些没学、哪些还欠着。详细清单见 `Unity学习记录.md`。

## 一、学习笔记文档与状态

| 文档 | 状态 | 一句话 |
|---|---|---|
| `Unity_渲染基础_学习笔记.md`（**合并版**） | 浅学 | Mesh / Shader / 渲染管线三篇合并；管线对比、Mesh 名词、三角形、最小 URP Shader、光照模型 |
| `Unity_四元数与万向节锁_学习笔记.md` | **未理解** | 会用 Quaternion API，但万向节锁的直觉没通；数值事实已记 |
| `Unity_灯光与粒子系统_学习笔记.md` | **没学过** | Light 点光源、ParticleSystem 的 main / emission / shape |
| `Unity_地形生成代码笔记.md` | 概念基本理解；代码细节待复习 | Terrain 是什么、一般会不会用已懂；BuildHeights / BuildSplat 等数学还待复习 |
| `Unity_名词速查.md` | 工具文档 | Terrain / 资产 / 编辑器 / 渲染名词速查 |
| `Unity_编辑器工具链面试总结.md` + `_从零实操.md` + `_问答与机制.md` | 已整理，未实操 | 五个扩展入口、SerializedObject、Undo、Prefab 覆盖表 |
| `Unity_CSharp反射与特性.md` | 已整理，未实操 | 反射、特性、IL2CPP 限制 |
| `Unity_ECS与DOTS面试总结.md` | 已整理，未实操 | Entity / Component / System、Archetype / Chunk、Job、Burst |
| 其余 25 个核心专题 + 笔试文档 | 已有 | 见总目录 |

## 二、面试体系里还没有专题文档的（缺口）

| 主题 | 面试频率 | 备注 |
|---|---|---|
| Addressables | 高 | 现在基本替代 AB，资源管理必问 |
| 网络同步 / 帧同步 | 中高 | 状态同步、帧同步、插值、预测回滚 |
| 自动化测试 / CI 构建 | 中 | Test Framework、batchmode |
| Timeline / Playable | 中 | 过场、剧情 |
| URP 进阶（Renderer Feature / 后处理） | 中 | 渲染方向 |
| Lua / xLua 实操 | 中 | 老项目 / 热更岗 |
| 图形学基础（矩阵、光照模型、阴影） | 中 | 渲染岗深问 |

## 三、有文档但还没实操的

- HybridCLR：Player 真实热更新闭环（只换 DLL 不重建 EXE）从未验证
- AssetBundle：打包 → 依赖 → 卸载 → 下载 → 版本清单，一条链没走完
- Profiler：没有一次带数字的实测
- Shader / URP：没写过一行 Shader / Shader Graph
- Animator / NavMesh / 物理：没亲手跑过
- 反射：缓存 MethodInfo、Delegate.CreateDelegate 实测没做
- ECS：没装包，没有 Baker 最小示例
- 编辑器工具：示例 9 个文件没在 Unity 里点过（Ctrl+Z、Override 蓝线、重导入）
- 算法：C# 版 BFS / Dijkstra / A* 没手写过

## 四、项目侧

| 项目 | 状态 |
|---|---|
| Chaos Kitchen | 游戏本体完成（90–95%）；AB 业务接管、热更 Hash、独立包回归未闭环 |
| RPGDemo | 场景 / 角色 / 背包代码已有；缺场景接线、材质、动画、试玩验证 |
| 新：地形生成 / 环境美术 | 已写 Editor 工具（TerrainGenerator、EnvironmentArtBuilder + ambientCG PBR 贴图），菜单待运行 |

## 五、建议的下一步（按性价比）

1. RPGDemo 编译 + 场景接线 → 30 秒可演示
2. 编辑器工具 9 个文件在 Unity 里点一遍
3. Chaos Kitchen：AB 真正接管 + 热更 Hash
4. Profiler 实测一次（带数字）
5. 补 Addressables（文档 + 小实操）
6. HybridCLR Player 闭环（看岗位）
