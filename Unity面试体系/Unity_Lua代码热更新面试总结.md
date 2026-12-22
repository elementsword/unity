# Unity Lua 代码热更新面试总结

## 1. 什么是 Lua 代码热更新

Lua 代码热更新是指：客户端内置 Lua 解释器和 C# 与 Lua 的交互层，运行时下载新的 Lua 脚本并执行，从而更新业务逻辑或修复问题。

它不是直接替换已经编译的 C# DLL，而是让可变业务逻辑运行在 Lua 中，或者预先为 C# 方法准备可被 Lua 接管的热修复入口。

常见 Unity Lua 框架包括 xLua、ToLua 等。本文以 xLua 的概念为例。

---

## 2. 为什么 Lua 能热更新

C# 代码通常会在构建客户端时编译，而 Lua 是脚本文本或字节码，可以在运行时由 Lua 虚拟机加载和执行。

```text
Unity 客户端
├── C# 基础框架
├── Lua 虚拟机
├── C# / Lua 交互层
└── Lua 启动入口

资源服务器
├── Lua 版本清单
└── 新 Lua 脚本包
```

客户端只要具备 Lua 虚拟机和必要的 C# 接口，就可以下载并执行新的 Lua 逻辑。

Lua 脚本能够调用哪些 Unity 功能，仍取决于客户端中已经存在并暴露给 Lua 的 C# 与 Unity API。

---

## 3. 两种常见模式

### Lua 业务逻辑模式

把经常变化的功能主要写在 Lua 中，例如：

- UI 逻辑；
- 活动和任务；
- 战斗流程；
- 技能逻辑；
- 部分游戏状态机。

更新时直接替换 Lua 脚本，覆盖范围较大。

### Lua Hotfix 模式

主要业务仍由 C# 编写，发生问题时用 Lua 函数替换预先支持热修复的 C# 方法。

这种方式适合紧急修复，但能够修改的范围取决于构建客户端时做好的配置和注入点。

---

## 4. Lua 更新流程

```text
客户端启动
  ↓
初始化基础 C# 框架
  ↓
请求 Lua 版本清单
  ↓
比较本地和远程 Hash
  ↓
下载并校验 Lua 脚本包
  ↓
保存到 persistentDataPath
  ↓
创建 LuaEnv
  ↓
自定义 Loader 优先读取补丁目录
  ↓
执行 main.lua 或 hotfix.lua
```

Lua 脚本可以作为普通文件、压缩包或 AssetBundle 内容进行分发。不论采用哪种容器，关键都是版本比较、下载、校验和加载新脚本。

---

## 5. Lua 语言核心知识

这一节只总结与 Unity 业务开发、运行时重载和面试密切相关的 Lua 语言知识。

### 5.1 常用语法与作用域

Lua 中只有 `nil` 和 `false` 为假，`0`、空字符串和空 table 都为真。

常见符号：

```text
.       访问 table 字段，例如 player.hp
:       调用方法并自动传入 self，例如 player:Attack()
..      拼接字符串
...     接收或转发可变参数
#       获取字符串字节长度或连续数组长度
~=      不等于
_       普通变量名，约定用于接收不关心的返回值
```

连续数组通常从 `1` 开始，用 `ipairs` 顺序遍历；字典用 `pairs` 遍历，且不要依赖 `pairs` 的顺序。`#array` 只适合中间没有 `nil` 的连续数组。

```lua
for index, item in ipairs(items) do
    print(index, item)
end

for key, value in pairs(config) do
    print(key, value)
end
```

`local` 控制词法作用域。不写 `local` 通常是在当前 `_ENV` 中读写全局变量，并不等于 C# 的 `public`。项目中应默认使用 `local`，通过模块返回的 table 暴露公开接口。

```lua
local PlayerService = {}

local playerCount = 0                 -- 模块私有状态
local function ValidateName(name)     -- 模块私有函数
    return name ~= nil and name ~= ""
end

function PlayerService.Create(name)   -- 对外公开的接口
    assert(ValidateName(name), "名字不能为空")
    playerCount = playerCount + 1
    return { id = playerCount, name = name }
end

return PlayerService
```

### 5.2 模块、`require` 与 `package.loaded`

Lua 模块文件通常创建一个局部 table，最后将它返回：

```lua
-- Game/Player.lua
local Player = {}

function Player.Attack()
    print("玩家攻击")
end

return Player
```

调用方通过 `require` 获得模块导出的值：

```lua
local Player = require("Game.Player")
Player.Attack()
```

`require` 不是把文件内容复制到当前文件。它大致执行以下流程：

```text
查询 package.loaded[模块名]
→ 已缓存：直接返回缓存
→ 未缓存：查找、编译并执行模块文件
→ 缓存模块的返回值
→ 将该值返回给调用方
```

因此，同一个模块通常只执行一次：

```lua
local PlayerA = require("Game.Player")
local PlayerB = require("Game.Player")

print(PlayerA == PlayerB)                              -- true
print(PlayerA == package.loaded["Game.Player"])       -- true
```

没有显式 `return` 的文件也可以被 `require` 执行；如果模块没有自行设置缓存值，成功加载后通常得到并缓存 `true`。可复用的业务模块最好明确返回 table。

清除缓存可以让文件重新执行：

```lua
local oldPlayer = package.loaded["Game.Player"]
package.loaded["Game.Player"] = nil
local newPlayer = require("Game.Player")

print(oldPlayer == newPlayer) -- false
```

重新执行文件通常会创建新的模块 table。其他模块中的旧局部引用、旧实例的 metatable 和已保存的旧函数不会自动指向新 table。因此运行时重载常保留旧模块 table 的身份，把新函数复制到旧 table 中，再让 `package.loaded` 继续指向旧 table。

### 5.3 table 的引用、相等与拷贝

table 是引用类型。赋值不会复制对象，只会让另一个变量指向同一个 table：

```lua
local playerA = { hp = 100 }
local playerB = playerA

playerB.hp = 50
print(playerA.hp) -- 50
print(playerA == playerB) -- true
```

两个内容相同但分别创建的 table 默认不相等，因为 `==` 比较的是 table 身份：

```lua
print({ hp = 100 } == { hp = 100 }) -- false
```

浅拷贝只复制最外层 table，嵌套 table 仍然共享：

```lua
local function ShallowCopy(source)
    local copy = {}
    for key, value in pairs(source) do
        copy[key] = value
    end
    return copy
end
```

深拷贝递归复制嵌套 table。完整实现还要用记录表保存“旧 table → 新 table”的映射，防止循环引用造成无限递归，并保留原数据中的共享引用关系：

```lua
local function DeepCopy(source, copied)
    if type(source) ~= "table" then
        return source
    end

    copied = copied or {}
    if copied[source] ~= nil then
        return copied[source]
    end

    local copy = {}
    copied[source] = copy

    for key, value in pairs(source) do
        copy[DeepCopy(key, copied)] = DeepCopy(value, copied)
    end

    return setmetatable(copy, getmetatable(source))
end
```

这里 `getmetatable(source)` 取得原对象的元表，`setmetatable(copy, ...)` 让副本继续使用相同的类方法。深拷贝普通 Lua table 并不会复制 Unity `GameObject` 等 C# 对象，只会保留它们的引用。

### 5.4 metatable、`__index` 与对象

Lua 没有原生 `class`。常见对象模型由实例 table、类 table、metatable 和 `__index` 组成：

```lua
local Player = {}
Player.__index = Player

function Player.New(name)
    local instance = {
        name = name,
        hp = 100
    }

    setmetatable(instance, Player)
    return instance
end

function Player:Attack()
    print(self.name .. "发起攻击")
end

return Player
```

调用：

```lua
local player = Player.New("亚瑟")
player:Attack()
```

查找过程：

```text
player 中没有 Attack
→ 查询 player 的 metatable
→ metatable.__index 是 Player
→ 找到 Player.Attack
→ 将 player 作为 self 调用
```

冒号只是语法糖：

```lua
function Player:Attack(target)
end

-- 等价于
function Player.Attack(self, target)
end

player:Attack(target)
-- 等价于
player.Attack(player, target)
```

`setmetatable(object, meta)` 给对象设置元表并返回 `object`；`getmetatable(object)` 获取它的元表。

这种动态查找对热重载有利：实例不保存方法副本，而是每次通过 `__index` 查找类方法。只要原地替换 `Player.Attack`，已经存在的实例下次调用也能获得新函数。

### 5.5 函数、闭包与 upvalue

Lua 函数是一等对象，可以被赋值、传参、返回和保存在 table 中。

闭包是引用了外部局部变量的函数，被它引用的外部局部变量叫 upvalue：

```lua
local function CreateCounter()
    local count = 0

    return function()
        count = count + 1
        return count
    end
end

local counter = CreateCounter()
print(counter()) -- 1
print(counter()) -- 2
```

按钮、事件和定时器经常保存闭包：

```lua
button.onClick:AddListener(function()
    player:Attack()
end)
```

只要回调仍被保存，它引用的 `player` 就可能继续存活。面板销毁时应注销事件、取消定时器并清理回调。

变量保存的是具体函数对象，而不是函数名：

```lua
local oldAttack = Player.Attack
Player.Attack = function() print("新攻击") end

Player.Attack() -- 新函数
oldAttack()     -- 旧函数
```

所以替换模块 table 中的函数，不会自动更新已经注册到事件、按钮、定时器或 C# 委托中的旧函数引用。运行中的旧协程也通常会继续执行暂停时保存的旧函数栈。

### 5.6 错误处理

`error` 主动抛出错误，立即终止当前调用路径并向上层传播；如果错误被保护调用捕获，外层程序仍可继续。

```lua
local function Divide(a, b)
    if b == 0 then
        error("除数不能为 0")
    end
    return a / b
end
```

`assert(condition, message)` 在条件为假时抛出错误，适合检查配置和程序内部约束；“金币不足”等正常业务失败应使用返回值，而不是异常。

`pcall` 捕获错误：

```lua
local success, result = pcall(Divide, 10, 0)

-- 成功：true, 函数返回值...
-- 失败：false, 错误信息
```

`xpcall` 允许指定错误处理函数，通常与 `debug.traceback` 配合获得调用栈：

```lua
local success, result = xpcall(
    function()
        return Divide(10, 0)
    end,
    function(message)
        return debug.traceback(tostring(message), 2)
    end
)
```

热重载、Lua 入口、网络回调和事件入口更适合使用 `xpcall`，因为除了知道失败，还需要脚本行号和调用链。补丁加载失败时应恢复原来的 `package.loaded` 缓存。

### 5.7 Lua 协程

Lua 原生协程用于把一段逻辑暂停并在之后继续执行。它不是操作系统线程，不会自动并行，也不会自动按秒等待。

```lua
local co = coroutine.create(function()
    print("开始施法")
    coroutine.yield("等待动画")
    print("造成伤害")
end)

local success, value = coroutine.resume(co)
print(success, value)                 -- true, 等待动画
print(coroutine.status(co))           -- suspended

success, value = coroutine.resume(co)
print(success, value)                 -- true, nil
print(coroutine.status(co))           -- dead
```

核心接口：

```text
coroutine.create(function)    创建协程，但不执行
coroutine.resume(co, ...)     第一次调用负责启动，之后从 yield 处继续
coroutine.yield(...)          暂停当前协程，并向调用者返回值
coroutine.status(co)          查询 suspended、running、normal 或 dead
```

`resume` 的第一个返回值表示是否成功。协程内部报错时，它返回 `false, 错误信息`，该协程随后变为 `dead`，所以调度器必须检查错误：

```lua
local success, result = coroutine.resume(co)
if not success then
    print("协程执行失败：" .. tostring(result))
end
```

常见框架中的 `Start`、`Wait` 并非 Lua 原生 API，而是对 `create`、`resume` 和 `yield` 的封装。比如 `Wait(1)` 通常只是 `yield(1)`，还需要游戏的 Update 调度器累计时间并再次 `resume`。

运行中或暂停中的协程保存当前调用栈、局部变量和 upvalue。热重载替换模块函数后，旧协程通常仍继续执行旧函数；更新或销毁对象时应停止关联协程，或者让协程恢复后动态查询模块 table 中的最新方法。

### 5.8 Lua GC、弱引用与生命周期

把变量或字段设为 `nil` 只会删除当前位置的引用，不代表对象立即销毁。Lua GC 会从仍然存活的入口沿引用关系查找对象：能找到的对象保留，完全不可达的对象才可以回收。

常见的长期引用入口包括：

- 全局变量和全局 Manager；
- `package.loaded`；
- 事件、按钮和定时器保存的回调；
- 正在运行或暂停的协程；
- 闭包的 upvalue；
- C# 保存的 Lua 函数、table 或委托。

纯 Lua table 即使循环引用，只要整个对象组从外部不可达，Lua GC 仍可将它们回收。真正常见的问题是长期存活的事件系统或 Manager 仍然引用对象。

弱引用 table 不会阻止对象回收：

```lua
local observer = setmetatable({}, {
    __mode = "v"
})

local player = { name = "亚瑟" }
observer.player = player

player = nil
collectgarbage("collect")

print(observer.player == nil) -- true
```

弱引用模式：

```text
__mode = "k"     键为弱引用
__mode = "v"     值为弱引用
__mode = "kv"    键和值都为弱引用
```

常用 GC 接口：

```lua
collectgarbage("collect")     -- 主动执行一次完整 GC
collectgarbage("count")       -- 查询 Lua 内存，通常返回 KB
collectgarbage("stop")        -- 停止自动 GC
collectgarbage("restart")     -- 恢复自动 GC
collectgarbage("step", 50)    -- 执行一个增量步骤
```

不要在每帧 `Update` 中执行完整 GC。高频创建临时 table、闭包和动态字符串会增加 GC 压力；事件不注销、定时器不取消和旧回调残留则会让对象保持可达，此时无论调用多少次完整 GC 都无法回收。

Lua GC 只管理 Lua 对象和绑定引用，不等于销毁 Unity `GameObject`、卸载纹理或释放 AssetBundle；Unity 对象和资源仍需调用对应的 Unity 生命周期 API。

---

## 6. xLua 基本调用

C# 创建 Lua 环境并执行代码：

```csharp
using UnityEngine;
using XLua;

public class LuaManager : MonoBehaviour
{
    private LuaEnv luaEnv;

    private void Awake()
    {
        luaEnv = new LuaEnv();
        luaEnv.DoString("CS.UnityEngine.Debug.Log('Lua started')");
    }

    private void Update()
    {
        luaEnv?.Tick();
    }

    private void OnDestroy()
    {
        luaEnv?.Dispose();
        luaEnv = null;
    }
}
```

Lua 调用 C#：

```lua
CS.UnityEngine.Debug.Log("Hello from Lua")

local go = CS.UnityEngine.GameObject("LuaObject")
go.transform.position = CS.UnityEngine.Vector3(1, 2, 3)
```

---

## 7. 自定义 Loader

自定义 Loader 的作用是决定 `require` 从哪里读取 Lua 文件。

```csharp
private byte[] LoadLuaFile(ref string moduleName)
{
    string relativePath =
        moduleName.Replace('.', '/') + ".lua";

    string patchPath = Path.Combine(
        Application.persistentDataPath,
        "Lua",
        relativePath
    );

    if (File.Exists(patchPath))
        return File.ReadAllBytes(patchPath);

    return null;
}
```

注册：

```csharp
luaEnv = new LuaEnv();
luaEnv.AddLoader(LoadLuaFile);
luaEnv.DoString("require 'main'");
```

常见加载优先级：

```text
热更新目录
    ↓ 找不到
安装包内置 Lua
    ↓ 找不到
加载失败并记录错误
```

正式项目还应校验模块名和最终路径，避免非法路径访问。

---

## 8. xLua Hotfix 示例

C# 中准备允许修复的类型：

```csharp
using XLua;

[Hotfix]
public class DamageCalculator
{
    public int Calculate(int attack, int defense)
    {
        // 错误实现
        return attack + defense;
    }
}
```

Lua 替换方法实现：

```lua
xlua.hotfix(
    CS.DamageCalculator,
    "Calculate",
    function(self, attack, defense)
        return math.max(1, attack - defense)
    end
)
```

客户端执行补丁脚本后，后续调用会进入 Lua 实现。

Hotfix 并不是毫无限制。需要在构建客户端前完成相关配置、代码生成和注入，不能更新后才决定给完全未准备的任意代码增加热修复能力。

---

## 9. C# 与 Lua 交互

常见方向：

```text
Lua → C#：调用 Unity API 和基础系统
C# → Lua：调用 Lua 函数、接口或委托
```

xLua 中经常见到：

- `LuaCallCSharp`：优化 Lua 调用 C# 的类型；
- `CSharpCallLua`：为 C# 调用 Lua 的委托或接口生成适配代码；
- `link.xml`：避免 IL2CPP 代码裁剪掉仅由 Lua 使用的类型；
- Wrapper / Bridge：完成参数转换和跨语言调用。

频繁跨语言调用会有额外成本。高频循环应尽量减少 Lua 与 C# 来回切换，可以一次传入完整数据或把高频底层计算保留在 C#。

---

## 10. 版本、安全和回滚

Lua 更新系统通常需要：

- Lua 文件版本清单和 Hash；
- 下载失败重试；
- 文件签名或可信来源校验；
- 脚本加密或混淆（不能代替安全校验）；
- 补丁灰度发布；
- 错误日志和监控；
- 保留上一版本脚本；
- 启动失败时自动回滚。

推荐流程：

```text
下载到临时目录
→ 校验签名和 Hash
→ 切换当前 Lua 版本指针
→ 启动 Lua
→ 启动失败则回滚旧版本
```

更新内容还必须符合目标平台和应用商店的发布政策。

---

## 11. 性能与常见问题

### 跨语言调用开销

Lua 和 C# 之间需要进行参数转换和桥接。大量细粒度调用可能影响性能，尤其是 `Update` 中频繁传递复杂对象。

### GC 和内存

Lua 自身的可达性、弱引用和高频临时对象见 5.8 节。Unity 与 xLua 交互还需要注意：

- C# 与 Lua 之间的装箱和参数转换；
- C# 长期持有但未释放的 Lua table、函数和委托；
- Lua 引用设为 `nil` 不等于销毁 Unity 原生对象；
- LuaEnv 没有正确 Tick 或 Dispose。

### IL2CPP 裁剪

某些只被 Lua 调用、没有直接 C# 引用的类型可能被裁剪，需要通过生成代码、配置或 `link.xml` 保留。

### 不能凭空增加底层能力

Lua 可以组合和调用客户端已有 API，但如果客户端中完全没有某个原生插件或底层接口，仅下载 Lua 脚本通常无法凭空增加它。

---

## 12. 常见面试问题

### Lua 热更新的原理是什么？

> 客户端预先内置 Lua 虚拟机和 C# 交互层，运行时下载新 Lua 脚本，通过自定义 Loader 加载并执行，从而更新由 Lua 承担的业务逻辑，或者使用 Lua 替换预先注入的 C# 方法。

### Lua 热更新和资源热更新有什么区别？

> 资源热更新主要替换 Prefab、贴图和场景等资源；Lua 热更新通过执行新脚本改变业务逻辑。两者都需要版本、下载、校验和回滚，但加载与运行机制不同。

### Lua 热更新能修改任意 C# 代码吗？

> 不能。Lua 可以调用客户端已暴露的 C# API；Hotfix 也需要在构建前配置和注入。完全没有预留接口或不存在于客户端中的底层能力，不能只靠 Lua 随意增加。

### 为什么选择 Lua？

> Lua 体积小、易嵌入、运行时可解释执行，并且有成熟的 C# 绑定方案，适合变化频繁的业务逻辑和线上补丁。

### Lua 逻辑全部替代 C# 是否合理？

> 通常不会全部替代。底层框架、性能敏感逻辑和 Unity 核心接口更适合放在 C#，活动、UI、任务等变化频繁的业务可以放在 Lua，需要根据性能和维护成本划分边界。

### 如何防止补丁导致客户端无法启动？

> 下载后先校验，在独立版本目录中保存脚本，通过版本指针切换；保留上一版本，并监控 Lua 启动结果，失败时自动回滚。

---

## 13. 面试回答模板

> Unity 的 Lua 代码热更新是在客户端中预先嵌入 Lua 虚拟机和 C#、Lua 交互层。启动时客户端比较 Lua 版本清单，下载并校验新脚本，保存到 persistentDataPath，然后通过自定义 Loader 优先加载补丁目录中的 Lua 文件。业务逻辑可以主要写在 Lua 中，也可以使用 xLua Hotfix 替换预先配置和注入的 C# 方法。实际项目还要处理跨语言调用性能、IL2CPP 裁剪、事件和 Lua 引用释放、脚本签名、灰度发布及失败回滚。Lua 热更新不是直接替换任意 C# DLL，它能够使用的能力仍受客户端已有代码和接口限制。

一句话记忆：

> Lua 热更新的核心是：客户端预埋 Lua 环境，远程下载脚本，自定义 Loader 加载，C# 与 Lua 互调，并保证校验和回滚。

## 参考资料

- [xLua 官方介绍](https://tencent.github.io/xLua/)
- [xLua Hotfix 指南](https://tencent.github.io/xLua/public/v1/guide/hotfix.html)
- [xLua 配置说明](https://tencent.github.io/xLua/public/v1/guide/configure.html)
- [Unity 脚本限制](https://docs.unity3d.com/ja/current/Manual/scripting-restrictions.html)
