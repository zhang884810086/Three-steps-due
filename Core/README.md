# Core 说明

规则代码不在这个目录里。本目录只有这份说明。

可执行的规则是 Unity 程序集 `SanBuQi.Core`，源文件在 `Unity/Assets/SanBuQi/Runtime/Core/`。程序集定义是同目录的 `SanBuQi.Core.asmdef`，`noEngineReferences` 为 true，源文件只使用 `System`，不引用 UnityEngine。

这里没有 `SanBuQi.Core.csproj`、`src/`、`tests/` 或 `version.json`。不能在本目录执行 `dotnet build` 或 `dotnet test`。

## 源文件

| 文件 | 作用 |
| --- | --- |
| `GameEngine.cs` | 开局和单步结算。入口是静态方法 `GameEngine.Step` |
| `GameRules.cs` | 标准、困难、极限三套参数，并转成 `Rules` |
| `Models.cs` | `GameState`、`Rules`、`MapDefinition`、`GameCommand` |
| `Pcg32.cs` | PCG XSH-RR 64/32，`NextInt` 做无偏取模 |
| `StateAudit.cs` | 状态约束和回放摘要 |
| `MapValidator.cs` | 地图字符、连通性和正式地图尺寸 |

## 调用方式

`GameEngine` 是静态类，没有 `ExecuteStep`，也没有 `PlayerCommand`。

```csharp
using SanBuQi.Core;

GameState state = GameEngine.CreateGame(map, rules, seed);
StepResult result = GameEngine.Step(state, GameCommand.Up);
```

`Step` 复制输入状态再计算。拒绝的操作不改原状态，也不消耗随机数。`StepResult` 给出新状态、是否接受、拒绝原因和事件列表。

方向只有四个：`GameCommand.Up`、`Down`、`Left`、`Right`，加上 `Settle`。`Direction` 与前四个命令的序号一致。上减少 y，下增加 y。

标准参数来自 `Unity/Assets/SanBuQi/Content/rules.json`，缺省的 `lightStay` 和 `dualRow` 为 0。困难和极限用 `GameRules.Hard`、`GameRules.Extreme`。

行为说明见仓库根目录 [游戏规则](../游戏规则.md)。字段和调用见 [规则引擎 API](../Docs/API/规则引擎API.md)。
