# Unity C# 委托、Action、Func 与 event

## 1. 它们之间的关系

```text
delegate：C#中的“方法类型”机制
Action：系统预定义的无返回值委托类型
Func：系统预定义的有返回值委托类型
event：给委托增加发布权限保护
```

委托变量保存的不是方法执行结果，而是“以后要调用哪个方法”。调用 `Invoke` 时才真正执行。

## 2. 自定义delegate

先声明一种方法签名：

```csharp
public delegate void DamageHandler(int damage);
```

它表示：这种委托只能保存“接收一个int并且没有返回值”的方法。

```csharp
private void ShowDamage(int damage)
{
    Debug.Log($"受到伤害：{damage}");
}

DamageHandler handler = ShowDamage;
handler.Invoke(10);
```

也可以直接调用：

```csharp
handler(10);
```

委托可以保存多个方法：

```csharp
handler += ShowDamage;
handler += PlayHitEffect;
handler?.Invoke(10);
```

调用时会按照委托调用列表依次同步执行。它不是消息队列，也不会自动切换线程。

## 3. Action

`Action` 是C#已经定义好的委托，因此很多时候不需要自己写delegate声明。

```csharp
Action noParameter;                  // 无参数、无返回值
Action<int> oneParameter;            // 一个int参数、无返回值
Action<int, string> twoParameters;    // int和string参数、无返回值
```

例如：

```csharp
Action<int> handler = ShowDamage;
handler?.Invoke(10);
```

它和下面的自定义类型表达相似的方法签名：

```csharp
public delegate void DamageHandler(int damage);
```

区别主要在于Action是系统通用类型，自定义delegate可以提供更明确的业务名称。

## 4. Func

`Func`用于有返回值的方法，最后一个泛型参数永远是返回值类型：

```csharp
Func<int, int> doubleValue;
// 接收int，返回int

Func<int, int, bool> compare;
// 接收两个int，返回bool
```

```csharp
Func<int, int, int> add = (left, right) => left + right;
int result = add.Invoke(10, 20);
```

这里前两个 `int` 是参数，最后一个 `int` 是返回值。

### Action和Func尖括号里的类型

泛型尖括号中的类型用来描述“这个委托能保存什么签名的方法”。

`Action`的所有泛型参数都是方法的输入参数类型，因为Action固定没有返回值：

```csharp
Action                       // void Method()
Action<int>                  // void Method(int value)
Action<int, string>          // void Method(int value, string text)
Action<int, string, bool>    // void Method(int value, string text, bool flag)
```

`Func`的最后一个泛型参数是返回值类型，前面的全部是输入参数类型：

```csharp
Func<int>                    // int Method()
Func<int, string>            // string Method(int value)
Func<int, float, bool>       // bool Method(int value, float amount)
```

例如：

```csharp
Func<int, string> convert = number => number.ToString();
```

可以对应到普通方法：

```csharp
string Convert(int number)
{
    return number.ToString();
}
```

记忆方式：

```text
Action<输入, 输入, ...>                 → 返回void
Func<输入, 输入, ..., 最后一个是输出>   → 有返回值
```

所以 `Func<int, bool>` 不是“Func作为返回值”，而是“这个委托保存的方法接收int并返回bool”。

### 没有形参的Lambda怎么写

Lambda左侧是参数列表，没有形参时必须写一对空括号：

```csharp
Action action = () => Debug.Log("执行");
action.Invoke();
```

只有一条表达式时可以直接写在箭头右侧：

```csharp
Action open = () => OpenSettingPanel();
Func<int> getScore = () => currentScore;
```

- `Action`要求没有返回值，所以第一段Lambda只执行操作；
- `Func<int>`要求返回int，表达式 `currentScore` 自动作为返回值。

有多条语句时使用大括号：

```csharp
Action restart = () =>
{
    ResetScore();
    LoadScene();
};
```

Unity Button的 `onClick` 本身没有参数，因此经常这样写：

```csharp
settingButton.onClick.AddListener(
    () => OpenSettingPanel()
);
```

如果事件本身会传参数，但当前逻辑不使用它，不能改成空括号，而是声明一个被忽略的形参：

```csharp
musicToggle.onValueChanged.AddListener(
    _ => RefreshAudioIcon()
);
```

因为 `Toggle.onValueChanged`要求监听函数能够接收一个bool；下划线只是表达“这个参数我不使用”。旧式匿名方法也能写成 `delegate { ... }`，现代Unity C#代码通常优先使用Lambda。

### Action和Func是否只有返回值区别

本质上是的：二者都是系统预定义的泛型委托，都可以保存命名方法或Lambda，也都可以作为参数、字段、局部变量和event的委托类型。核心区别是Action返回void，Func必须声明返回值。

实际使用还要注意：

- 多个方法通过 `+=` 加入Action时，它们会依次执行；
- Func也能成为多播委托，但直接Invoke时只能得到调用列表中最后一个方法的返回值，前面方法的返回值会被丢弃，因此通常不把Func当一对多通知使用；
- `async` Lambda赋给Action通常形成 `async void`，异常和等待不易管理；需要可等待异步回调时通常使用 `Func<Task>` 或 `Func<T, Task>`；
- Action和Func无法清晰表达带 `ref/out/in` 的特殊签名，这类情况应声明自定义delegate。

## 5. 回调中的Action

之前AssetBundle示例中的回调：

```csharp
IEnumerator LoadAssetAsync<T>(Action<T> callback)
{
    T loadedAsset = ...;
    callback?.Invoke(loadedAsset);
}
```

`callback`是一个Action委托参数，由调用者传进来：

```csharp
StartCoroutine(LoadAssetAsync<Sprite>(sprite =>
{
    image.sprite = sprite;
}));
```

执行过程：

```text
调用者把处理Sprite的方法传进去
    ↓
异步加载完成
    ↓
加载函数调用callback.Invoke(loadedAsset)
    ↓
调用者的Lambda得到Sprite并设置Image
```

这里的Action不是协程返回值，而是把异步结果通知给调用者的回调函数。

## 6. event

普通委托字段如果是public，外部不仅能订阅，还能覆盖和主动触发：

```csharp
public Action<int> HealthChanged;
```

外部可能执行：

```csharp
player.HealthChanged = null;
player.HealthChanged?.Invoke(999);
```

这会破坏发布者对事件的控制。因此通常声明为：

```csharp
public event Action<int> HealthChanged;
```

加上 `event` 后：

- 外部可以使用 `+=` 订阅；
- 外部可以使用 `-=` 取消订阅；
- 外部不能直接赋值清空；
- 外部不能调用Invoke；
- 只有声明事件的类负责发布事件。

所以：

```csharp
public event Action<int> HealthChanged;
```

可以拆成：

```text
event           权限保护修饰符
Action<int>     委托类型：接收int、无返回值
HealthChanged   事件名称
```

## 7. Unity完整示例

发布者：

```csharp
using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public event Action<int> HealthChanged;
    public event Action Died;

    [SerializeField]
    private int health = 100;

    public void TakeDamage(int damage)
    {
        health = Mathf.Max(health - damage, 0);

        HealthChanged?.Invoke(health);

        if (health == 0)
            Died?.Invoke();
    }
}
```

订阅者：

```csharp
using UnityEngine;
using UnityEngine.UI;

public class HealthUI : MonoBehaviour
{
    [SerializeField]
    private PlayerHealth playerHealth;

    [SerializeField]
    private Slider healthSlider;

    private void OnEnable()
    {
        playerHealth.HealthChanged += HandleHealthChanged;
    }

    private void OnDisable()
    {
        playerHealth.HealthChanged -= HandleHealthChanged;
    }

    private void HandleHealthChanged(int health)
    {
        healthSlider.value = health;
    }
}
```

当PlayerHealth发布事件时，它不需要知道HealthUI的具体实现。以后还可以让音效、动画和任务系统分别订阅同一个事件。

## 8. delegate、Action和event对比

| 名称 | 本质 | 典型用途 |
|---|---|---|
| `delegate` | 声明一种自定义方法类型 | 需要明确业务名称的方法签名 |
| `Action` | 系统预定义的无返回值委托 | 回调、通知、事件类型 |
| `Func` | 系统预定义的有返回值委托 | 计算、选择器、条件函数 |
| `event` | 限制委托只能由声明者发布 | 对外发布状态变化 |

常见写法：

```csharp
Action<int> callback;               // 普通回调
Func<int, bool> condition;           // 输入int，返回bool
public event Action<int> Changed;    // 对外事件
```

## 9. Unity使用注意

- 在 `OnEnable` 订阅时，通常在 `OnDisable` 取消订阅；
- 长生命周期发布者引用短生命周期订阅者时，如果不取消订阅，可能造成无效调用或对象无法释放；
- 静态事件跨场景保留，更要清理订阅；
- 不要使用两个临时Lambda分别订阅和取消，它们通常不是同一个委托实例；
- 一个订阅者抛出异常时，普通多播委托的后续调用可能被中断；
- `?.Invoke(...)` 中的 `?.` 表示只有存在订阅者时才调用；
- C# event默认同步立即执行，不是消息队列。

错误的Lambda取消方式：

```csharp
player.HealthChanged += value => UpdateUI(value);
player.HealthChanged -= value => UpdateUI(value);
```

两次创建的Lambda通常不是同一个实例。应该保存委托：

```csharp
private Action<int> healthHandler;

private void Awake()
{
    healthHandler = value => UpdateUI(value);
}

private void OnEnable()
{
    player.HealthChanged += healthHandler;
}

private void OnDisable()
{
    player.HealthChanged -= healthHandler;
}
```

## 10. 面试简答

> 委托是类型安全的方法引用，可以保存并调用一个或多个签名匹配的方法。Action和Func是系统预定义的泛型委托，Action没有返回值，Func的最后一个泛型参数是返回值。event是在委托基础上增加发布权限限制，外部只能订阅和取消订阅，只有声明者能触发事件。Unity中常用event解耦玩法、UI、音效等模块，并在OnEnable/OnDisable中成对管理订阅。普通事件默认同步执行，不是消息队列。

## 11. 与C++可调用对象的对应

C#委托与C++函数对象概念相近，但最接近的是 `std::function`：

```csharp
Action<int> callback;
Func<int, int> converter;
```

大致对应：

```cpp
std::function<void(int)> callback;
std::function<int(int)> converter;
```

C++中的几个概念要区分：

- 函数指针如 `void (*callback)(int)`，主要保存指定签名的普通/静态函数地址；
- 函数对象（Functor）是重载了 `operator()` 的类对象，可以携带成员状态；
- Lambda也是一种可调用对象，捕获变量时会携带状态；
- `std::function<R(Args...)>` 是通用可调用包装器，可以统一保存函数、Lambda和函数对象。

C#委托内部可以理解为保存“目标对象 + 方法”信息，静态方法没有实例目标；多播委托还维护调用列表。C++标准库没有与C# `event` 完全相同的关键字，通常通过观察者模式、回调容器或信号槽库限制订阅与发布。
