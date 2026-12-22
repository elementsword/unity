# Unity 灯光与粒子系统（学习笔记）

> **状态：没学过（2026-12-22 用户标记）**
> 来源：RPGDemo 传送门代码里的 `PortalLight`（点光源）与 `PortalParticles`（粒子）。

## 1. 点光源 `Light`

```csharp
var lightGo = new GameObject("PortalLight");
lightGo.transform.SetParent(root.transform, false);     // 挂到传送门根节点下，保留局部坐标
lightGo.transform.localPosition = new Vector3(0f, 2.5f, 0f);   // 比环中心高 2.5 米
var l = lightGo.AddComponent<Light>();

l.type = LightType.Point;            // 点光：从一个点向四周照
l.color = new Color(0.2f, 0.9f, 1f);  // 青色
l.intensity = 5f;                     // 亮度
l.range = 12f;                        // 照到 12 米外（再远就没有光了）
```

| 属性 | 含义 |
|---|---|
| `Light.type` | `Directional` 平行光（太阳）、`Point` 点光（灯泡）、`Spot` 聚光（手电筒） |
| `color` | 光的颜色 |
| `intensity` | 亮度 |
| `range` | 点光/聚光的影响距离 |
| `shadows` | 是否投影（没写时默认） |
| `AddComponent<Light>()` | 给物体加上 Light 组件 |

为什么 PortalLight 用 Point：传送门要“把周围一圈染成青色”，需要一个从传送门中心向四面八方照的光。

URP 注意：实时点光属于 additional light，数量受管线设置限制（每对象最多几盏），太多会贵。

## 2. 粒子系统 `ParticleSystem`

传送门周围那些“绕着环飘的小光点”，用 Unity 内置的 **ParticleSystem**（粒子模拟器）做。

```csharp
var psGo = new GameObject("PortalParticles");
psGo.transform.SetParent(root.transform, false);
psGo.transform.localPosition = new Vector3(0f, 2.5f, 0f);
var ps = psGo.AddComponent<ParticleSystem>();
```

一个粒子系统由若干**模块（Module）**组成，代码里用 `ps.xxx` 拿到对应模块：

| 模块 | 管什么 |
|---|---|
| `main` | 主设置：寿命、速度、大小、颜色、最大数量、是否循环 |
| `emission` | 发射：每秒发多少 |
| `shape` | 发射形状：从哪发（点、球、圆、锥…） |
| `colorOverLifetime` / `sizeOverLifetime` | 随生命变化颜色/大小 |
| `noise` | 让粒子乱飘 |
| `renderer` | 粒子怎么画（材质、渲染模式） |

### 2.1 `main` 的字段

```csharp
var main = ps.main;   // MainModule 是 struct，但里面存着对 particle system 的引用
                      // 所以改 main 的字段 = 改到系统本身
main.startLifetime = 1.5f;   // 每个粒子活 1.5 秒
main.startSpeed    = 0.2f;   // 初始速度
main.startSize     = 0.1f;   // 粒子大小
main.startColor    = new Color(0.3f, 1f, 1f, 0.8f);   // 青白色（带 alpha）
main.maxParticles  = 200;    // 同屏上限
main.loop          = true;   // 循环发射
```

`var main = ps.main` 这行的坑：`MainModule` 是 **struct**，平时 struct 复制是一份副本；但 Unity 的粒子模块结构体内部保存了系统引用，改它的字段会写回系统——所以不能按普通 struct 的“改了没用”来理解。

### 2.2 `emission`

```csharp
var emission = ps.emission;
emission.rateOverTime = 30f;   // 每秒发射 30 个粒子
```

### 2.3 `shape`

```csharp
var shape = ps.shape;    // ShapeModule
shape.shapeType = ParticleSystemShapeType.Circle;  // 发射形状 = 圆
shape.radius = 2f;               // 圆半径 2 米（和传送门 torus 的半径对上）
shape.radiusThickness = 0.05f;   // 发射厚度：0.05 = 只在圆周附近很薄的一圈发
```

`radiusThickness` 是“从半径的多少比例处发射”：0 = 全部在圆周上，1 = 整个圆面都发。0.05 就是贴近边的一圈。

### 2.4 还没注意的地方

- 新建的 `ParticleSystem` 带一个 `ParticleSystemRenderer`，**需要指定材质**；URP 下用内置默认粒子材质可能显示粉色（要用 URP/Particles 系 shader）。
- `main.playOnAwake` 默认 true，加了组件且物体激活就会开始播。
- 粒子特效的性能看：粒子数量 × 透明面积（Overdraw）。

## 3. 对应代码里的注释

- `lightGo` / `l`：点光源这一块；
- `psGo` / `ps`：粒子这一块；
- `main` / `emission` / `shape`：粒子的三个模块；
- 注释里“main 是 struct 属性——改它的字段才落到系统里”说的就是 2.1 那个坑。

## 4. 待学（缺口）

- Unity 光照类型、烘焙（Baked）与实时（Realtime）的区别、URP 灯光限制；
- Light 的阴影设置、light cookie、内置光照模型；
- ParticleSystem 其余模块：colorOverLifetime、sizeOverLifetime、noise、collision、sub-emitter；
- 粒子渲染材质（URP Particles/Unlit）、渲染模式（Billboard/Stretch/Mesh）；
- 粒子性能（Overdraw、数量的代价）。

## 5. 资料

- Unity 手册：Light、ParticleSystem、ParticleSystem modules
- 配套专题：`Unity渲染与性能优化面试总结.md`（灯光/Overdraw 性能）、`Unity_Shader入门_学习笔记.md`
