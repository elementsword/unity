# BFS、Dijkstra、A* 对比与代码说明

本目录包含三个寻路算法，每个算法各有一份独立的 C# 和 C++17 示例：

```text
BFS.cs / BFS.cpp
Dijkstra.cs / Dijkstra.cpp
AStar.cs / AStar.cpp
```

## 三者关系

| 算法 | 适用图 | 核心容器 | 是否保证最短 |
|---|---|---|---|
| BFS | 所有边成本相同的无权图 | 普通队列 | 是，最少步数 |
| Dijkstra | 边权非负的带权图 | 最小堆 | 是，最低总代价 |
| A* | 边权非负且有明确目标 | 最小堆，按 `F=G+H` | H 不高估且实现正确时是 |

关系可以记成：

```text
A* 的 H = 0
→ 退化为 Dijkstra

Dijkstra 中所有移动成本相同
→ 可以使用 BFS，更简单
```

## 示例地图

六份代码使用同一张地图：

```text
1 1 1 1 1 1 1
1 # # # # # 1
S 9 9 9 9 9 G
1 1 1 1 1 1 1
1 1 1 1 1 1 1
```

- `0/#` 表示障碍；
- 正数表示进入格子的成本；
- `S=(0,2)`，`G=(6,2)`；
- 只允许上下左右移动。

BFS 不关心权重，会选择穿过中间高成本格子的最少步数路径。Dijkstra 和 A* 会绕到下面的低成本区域，选择总代价更小、但步数更多的路径。

## 运行方式

C# 文件是纯 C#，没有依赖 `UnityEngine`，可以单独放进控制台项目运行，也可以把 `FindPath` 核心代码移入 Unity 项目。

```text
分别编译 BFS.cs、Dijkstra.cs、AStar.cs
```

C++ 示例使用 C++17：

```bash
g++ -std=c++17 BFS.cpp -o bfs
g++ -std=c++17 Dijkstra.cpp -o dijkstra
g++ -std=c++17 AStar.cpp -o astar
```

## Unity 中使用时的转换

示例使用整数网格坐标 `Point(x,y)`。在 Unity 中通常还需要两步转换：

```text
世界坐标 → 网格坐标
寻路得到网格路径
网格坐标 → 世界坐标
```

大量单位同时寻路时，不要让所有角色每帧重新计算完整路径。可以降低频率、分帧处理、缓存路径、分层寻路，或将纯数据计算放入 Job System。
