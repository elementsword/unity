# Unity C# 常用集合与 LINQ

## 1. 先分清两个概念

- `List`、`Dictionary`、`HashSet`、`Queue`、`Stack` 是保存数据的集合/数据结构。
- LINQ 是查询集合的一套API，可以对数组、List、Dictionary等集合进行筛选、转换、排序和分组。
- `Dictionary` 负责“数据怎么存”，LINQ负责“从已有数据中查什么”。

使用泛型集合通常需要：

```csharp
using System.Collections.Generic;
```

使用LINQ需要：

```csharp
using System.Linq;
```

### 哪些对象可以使用LINQ

普通LINQ扩展方法主要作用于实现了 `IEnumerable<T>` 的“可枚举序列”。常见可用对象包括：

```csharp
int[] array;
List<int> list;
LinkedList<int> linkedList;
HashSet<int> set;
Queue<int> queue;
Stack<int> stack;
Dictionary<int, string> dictionary;
```

例如：

```csharp
array.Where(value => value > 0);
list.OrderBy(value => value);
set.Any(value => value == 10);
queue.Count(value => value > 0);
```

Dictionary枚举出来的元素是 `KeyValuePair<TKey,TValue>`，因此可以查询键值对，也可以只查询Keys或Values：

```csharp
dictionary.Where(pair => pair.Key > 100);
dictionary.Keys.Where(id => id > 100);
dictionary.Values.Where(name => name.Length > 3);
```

数组、List等集合中保存的是Unity对象时同样可以使用：

```csharp
List<Enemy> enemies;
Enemy[] foundEnemies;

enemies.Where(enemy => enemy.Health > 0);
foundEnemies.OrderBy(enemy => enemy.transform.position.x);
```

单个普通对象不能直接使用集合LINQ，因为它不是序列：

```csharp
Enemy enemy;
// enemy.Where(...) // 错误：Enemy不是集合。
```

其他前提与注意点：

- 文件顶部需要 `using System.Linq;`，或者手动调用 `Enumerable.Where(...)`；
- 源集合不能是null，否则查询或枚举时会抛异常；
- Lambda中使用的字段、属性和方法必须是元素类型实际拥有的成员；
- 多数LINQ方法返回 `IEnumerable<T>` 查询，需要foreach枚举，或调用 `ToList/ToArray` 保存结果；
- 数据库场景还存在面向 `IQueryable<T>` 的LINQ，但Unity常规内存集合主要使用IEnumerable版本。

## 2. 最常用集合

| 类型 | 核心特点 | 常见Unity场景 |
|---|---|---|
| `T[]` | 长度固定、按下标访问 | 固定方向、固定配置、底层API参数 |
| `List<T>` | 有顺序、长度可变、可按下标访问 | 敌人列表、背包显示列表、排行榜 |
| `Dictionary<TKey,TValue>` | 使用唯一Key快速查找Value | 物品ID查配置、玩家ID查数据 |
| `HashSet<T>` | 元素不重复、快速判断是否存在 | 已解锁ID、对象池防重复归还 |
| `Queue<T>` | 先进先出 | 消息队列、波次任务、对象池空闲队列 |
| `Stack<T>` | 后进先出 | UI返回栈、撤销操作、状态回退 |

从常见底层实现理解：

- `T[]` 是固定长度数组；
- `List<T>` 是可以自动扩容的动态数组，不是链表；
- `LinkedList<T>` 才是双向链表；
- `Dictionary<TKey,TValue>` 是基于哈希表的键值映射；
- `HashSet<T>` 是基于哈希表的不重复元素集合；
- .NET中的 `Queue<T>` 和 `Stack<T>` 通常也使用数组结构实现，但对外分别提供先进先出和后进先出的操作规则。

### 数组 `T[]`

```csharp
int[] damages = { 10, 20, 30 };
int first = damages[0];
```

数组长度创建后不能改变。按下标读取很快，适合元素数量固定的场景。

### `List<T>`

```csharp
List<string> enemies = new List<string>();
enemies.Add("Slime");
enemies.Add("Boss");

string first = enemies[0];
enemies.Remove("Slime");
```

`List`本质上类似“可自动扩容的数组”：

- 保留元素顺序；
- 按下标读取通常是O(1)；
- 尾部Add通常很快；
- 按值查找、删除以及在中间插入通常是O(n)。

遍历时不要直接增删同一个List，否则通常会抛出“集合已被修改”异常。需要删除多个元素时可以倒序遍历。

```csharp
for (int i = enemies.Count - 1; i >= 0; i--)
{
    if (enemies[i] == null)
        enemies.RemoveAt(i);
}
```

### `LinkedList<T>`

`LinkedList<T>` 是双向链表，每个节点同时保存前一个节点和后一个节点的引用：

```text
null <- A <-> B <-> C -> null
```

```csharp
LinkedList<string> names = new LinkedList<string>();
LinkedListNode<string> first = names.AddFirst("A");
names.AddAfter(first, "B");
names.AddLast("C");
```

已知节点时，在节点前后插入或删除很方便；但不能像List一样通过 `names[2]` 随机访问。Unity普通业务中List更常见，只有确实需要频繁在已知节点前后插入、删除时才考虑LinkedList。

### `Dictionary<TKey,TValue>`

Dictionary保存Key和Value的对应关系。Key必须唯一。

```csharp
Dictionary<int, string> itemNames =
    new Dictionary<int, string>();

itemNames.Add(1001, "Sword");
itemNames[1002] = "Shield";
```

读取数据优先使用 `TryGetValue`：

```csharp
if (itemNames.TryGetValue(1001, out string itemName))
{
    Debug.Log(itemName);
}
```

常用操作：

```csharp
bool exists = itemNames.ContainsKey(1001);
bool removed = itemNames.Remove(1001);
int count = itemNames.Count;

foreach (KeyValuePair<int, string> pair in itemNames)
{
    Debug.Log($"ID={pair.Key}, Name={pair.Value}");
}
```

需要注意：

- `Add`遇到重复Key会抛异常；
- `dictionary[key] = value` 可以新增，也会覆盖已有Value；
- 读取不存在的 `dictionary[key]` 会抛 `KeyNotFoundException`；
- 平均查找、添加、删除接近O(1)，最坏情况可能退化；
- 不应依赖Dictionary的遍历顺序；
- Unity Inspector/JsonUtility默认不能直接序列化普通Dictionary。

典型Unity用途是通过物品ID查配置：

```csharp
Dictionary<int, ItemData> itemsById =
    new Dictionary<int, ItemData>();

if (itemsById.TryGetValue(itemId, out ItemData item))
{
    inventory.Add(item);
}
```

### `HashSet<T>`

HashSet只保存元素本身，并保证不重复。

```csharp
HashSet<int> unlockedIds = new HashSet<int>();

bool firstAdd = unlockedIds.Add(10);  // true
bool secondAdd = unlockedIds.Add(10); // false
bool unlocked = unlockedIds.Contains(10);
unlockedIds.Remove(10);
```

如果只关心“某个值是否存在”，通常使用HashSet比List.Contains更合适。它还支持交集、并集和差集操作。

### `Queue<T>`

Queue是先进先出：最早进入的元素最先取出。

```csharp
Queue<string> tasks = new Queue<string>();
tasks.Enqueue("任务A");
tasks.Enqueue("任务B");

string next = tasks.Peek();    // 查看A，不删除
string result = tasks.Dequeue(); // 取出并删除A
```

空队列调用 `Peek` 或 `Dequeue` 会抛异常，因此通常先检查 `Count > 0`。

### `Stack<T>`

Stack是后进先出：最后进入的元素最先取出。

```csharp
Stack<string> panels = new Stack<string>();
panels.Push("MainMenu");
panels.Push("Settings");

string current = panels.Peek(); // Settings
string closed = panels.Pop();   // 取出并删除Settings
```

## 3. 怎么选择

- 需要按位置和顺序访问：`List<T>`。
- 已知唯一ID，需要快速找到对象：`Dictionary<TKey,TValue>`。
- 只需要保证不重复或快速判断存在：`HashSet<T>`。
- 按到达先后顺序处理：`Queue<T>`。
- 做返回、撤销、回退：`Stack<T>`。
- 数量创建后固定：数组 `T[]`。
- 频繁在已知节点前后插入或删除，并且不需要下标访问：`LinkedList<T>`。

例如背包可以同时使用多个结构：List保存显示顺序，Dictionary通过物品ID快速查找，HashSet记录已解锁物品。

## 4. LINQ是什么

LINQ可以把集合查询写成连续步骤：

```csharp
List<PlayerScore> topPlayers = players
    .Where(player => player.Score >= 100)
    .OrderByDescending(player => player.Score)
    .ThenBy(player => player.Name)
    .ToList();
```

含义依次是：

1. 从players中筛选分数至少100的玩家；
2. 按分数从高到低排序；
3. 分数相同时按名字排序；
4. 把查询结果真正保存成新的List。

`player => player.Score >= 100` 是Lambda表达式，可以理解为一个临时判断函数：输入一个player，返回它是否满足条件。

### LINQ括号里的Lambda到底是什么

以这一句为例：

```csharp
numbers.Where(number => number >= 5)
```

`Where(...)` 是一个方法，括号里需要传入一个“判断函数”。`number => number >= 5` 就是传给Where的方法参数，而不是Where固定的语法。它等价于先定义普通方法再传入方法名：

```csharp
private bool IsQualified(int number)
{
    return number >= 5;
}

IEnumerable<int> result = numbers.Where(IsQualified);
```

Where内部逻辑可以简化理解为：

```csharp
foreach (int number in numbers)
{
    if (IsQualified(number))
    {
        // 返回这个元素
    }
}
```

它的关键参数类型类似：

```csharp
Func<int, bool> predicate
```

含义是“接收一个int，返回一个bool的函数”。Lambda左侧的 `number` 代表当前遍历到的元素，右侧必须产生bool；true保留，false丢弃。变量名可以任意修改：

```csharp
numbers.Where(x => x >= 5)
```

`Select`和 `OrderBy` 虽然同样接收Lambda，但使用返回值的方式不同：

```csharp
numbers.Select(number => number.ToString());
// Lambda返回转换后的新元素。

players.OrderBy(player => player.Score);
// Lambda返回用于排序的Key。
```

所以判断括号里的Lambda含义时，要先看外面的方法需要什么：Where/Any需要bool条件，Select需要转换结果，OrderBy需要排序Key。

## 5. 常用LINQ方法

| 用途 | 常用方法 | 作用 |
|---|---|---|
| 筛选 | `Where` | 保留满足条件的元素 |
| 转换 | `Select` | 把每个元素转换成另一种结果 |
| 查找 | `First`、`FirstOrDefault`、`Single` | 取得一个符合条件的元素 |
| 判断 | `Any`、`All`、`Contains` | 判断是否存在、是否全部满足、是否包含 |
| 排序 | `OrderBy`、`OrderByDescending`、`ThenBy` | 按一个或多个字段排序 |
| 统计 | `Count`、`Sum`、`Average`、`Min`、`Max` | 计算数量、合计和极值 |
| 去重/分组 | `Distinct`、`GroupBy` | 去掉重复元素或按Key分组 |
| 分页 | `Skip`、`Take` | 跳过前N个、取得N个 |
| 生成集合 | `ToList`、`ToArray`、`ToDictionary` | 立即执行查询并生成具体集合 |

### 筛选 `Where`

```csharp
IEnumerable<Enemy> aliveEnemies =
    enemies.Where(enemy => enemy.Health > 0);
```

### 转换 `Select`

```csharp
List<string> names = enemies
    .Select(enemy => enemy.name)
    .ToList();
```

`Select`是把每个元素转换成另一种结果，不会自动修改原对象。

### 查找

```csharp
Enemy firstBoss = enemies.FirstOrDefault(enemy => enemy.IsBoss);
bool hasBoss = enemies.Any(enemy => enemy.IsBoss);
bool allAlive = enemies.All(enemy => enemy.Health > 0);
```

- `First` 找不到会抛异常；
- `FirstOrDefault` 找不到返回默认值，引用类型通常是null，int则是0；
- `Single` 要求结果必须恰好一个，否则抛异常；
- `Any` 只判断是否至少存在一个，通常不必先调用Count。

### 排序

```csharp
List<Enemy> sorted = enemies
    .OrderBy(enemy => enemy.Distance)
    .ThenByDescending(enemy => enemy.Level)
    .ToList();
```

LINQ排序返回新的查询结果，不会修改原List。要原地排序可以使用 `List<T>.Sort()`。

### 统计和聚合

```csharp
int aliveCount = enemies.Count(enemy => enemy.Health > 0);
int totalHealth = enemies.Sum(enemy => enemy.Health);
float average = enemies.Average(enemy => enemy.Health);
int maximum = enemies.Max(enemy => enemy.Health);
```

空集合调用 `Average`、`Max`、`Min` 可能抛异常，应先判断是否有元素。

### 去重和分组

```csharp
List<int> uniqueIds = ids.Distinct().ToList();

var groups = enemies.GroupBy(enemy => enemy.Type);
foreach (var group in groups)
{
    Debug.Log($"类型={group.Key}, 数量={group.Count()}");
}
```

### 分页 `Skip` 和 `Take`

```csharp
List<PlayerScore> secondPage = players
    .OrderByDescending(player => player.Score)
    .Skip(10)
    .Take(10)
    .ToList();
```

这表示跳过排行榜前10名，再取得接下来的10名。

### 转换为Dictionary

```csharp
Dictionary<int, ItemData> itemsById = items
    .ToDictionary(item => item.Id, item => item);
```

第一个Lambda决定Key，第二个Lambda决定Value。若多个元素产生相同Key，`ToDictionary`会抛出重复Key异常。

## 6. LINQ的延迟执行

很多LINQ方法返回 `IEnumerable<T>`，创建查询时还没有立刻遍历集合：

```csharp
IEnumerable<Enemy> query =
    enemies.Where(enemy => enemy.Health > 0);

// 到foreach时才真正执行Where。
foreach (Enemy enemy in query)
{
    Debug.Log(enemy.name);
}
```

如果原集合在查询创建后发生变化，之后枚举时结果也可能变化。调用 `ToList()` 或 `ToArray()` 会立即执行并保存一份当时的结果。

## 7. Unity中的性能注意

LINQ适合菜单初始化、配置整理、编辑器工具、低频业务代码，代码通常更清晰。但在 `Update`、大量敌人AI和每帧UI刷新中频繁使用可能产生：

- 迭代器和委托开销；
- `ToList`、`ToArray`产生的新集合分配；
- 排序和多次枚举成本；
- 闭包导致的额外GC分配。

因此不是“Unity不能用LINQ”，而是高频路径先考虑普通循环、复用List，并通过Profiler验证。

```csharp
// 高频逻辑中可以复用结果List，避免每帧ToList。
aliveEnemies.Clear();
foreach (Enemy enemy in enemies)
{
    if (enemy.Health > 0)
        aliveEnemies.Add(enemy);
}
```

## 8. 面试简答

> List是有序的动态数组，适合顺序遍历和按索引访问；Dictionary使用唯一Key映射Value，平均可以O(1)查找；HashSet保存不重复元素并适合快速判断存在；Queue先进先出，Stack后进先出。LINQ是面向集合的查询API，常用Where、Select、OrderBy、FirstOrDefault、Any和GroupBy。LINQ可读性好，但具有延迟执行、多次枚举和临时分配等特点，Unity每帧高频逻辑中应谨慎使用并通过Profiler验证。
