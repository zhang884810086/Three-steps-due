# 规则引擎 API

程序集 `SanBuQi.Core`，命名空间 `SanBuQi.Core`。源文件在 `Unity/Assets/SanBuQi/Runtime/Core/`。不引用 Unity。

结算入口是静态类 `GameEngine`。没有实例方法 `ExecuteStep`，也没有 `PlayerCommand`。

## 命令和方向

```csharp
public enum Direction { Up, Down, Left, Right }
public enum GameCommand { Up, Down, Left, Right, Settle }
```

前四个命令和 `Direction` 序号相同。`GameEngine.Opposite` 是枚举值异或 1：上与下互换，左与右互换。`Offset` 里上减少 y，下增加 y。

## 开局和单步

```csharp
public static GameState CreateGame(MapDefinition map, Rules rules, ulong seed)
public static StepResult Step(GameState input, GameCommand command)
public static StepResult StepLegacyReplay(GameState input, GameCommand command)
public static string Rejection(GameState state, GameCommand command)
public static List<GameCommand> GetAvailableActions(GameState state)
public static bool CanSettle(GameState state)
```

`CreateGame` 校验规则和地图，用 `Pcg32(seed, 54)` 重抽滑格并放置光点。

`Step` 复制输入。拒绝时 `Accepted` 为 false，`Reason` 为拒绝原因，状态与输入一致。接受时 `steps` 加 1，`Events` 按发生顺序给出 `Moved`、`Pushed`、`Collected`、`Damaged`、`Spawned`、`Settled`、`Ended`。

`StepLegacyReplay` 与 `Step` 相同，但放置光点时每格权重为 1。回放只在旧档没有光点年龄、并且按现行权重对不上摘要时使用它。

`CanSettle`：未结束、第一排非空、分数不少于 `settleCost`、当前位置在拐角列表里。

`SecondRowVisible`：`dualRow > 0`，且 `secondTurns >= 6` 或第二排已经有方向。常量 `SecondRowAfter` 为 6。

`ShownHint(honest, cell, real)`：真提示返回 `real`；假提示返回 `(real + 1 + ((x + y) 的最低位)) mod 4`。

`LightWeight(map, cell)`：5×5 窗口里空地不超过一半则为 2，否则为 1。越界格不计入窗口。

## 状态

`GameState` 的主要字段：

| 字段 | 含义 |
| --- | --- |
| `map` `rules` | 本局地图和规则副本。滑格重抽和菱形被吃掉会改这份地图，不改 JSON |
| `position` `health` `score` | 位置、生命、分数 |
| `collected` `combo` `bonus` `settles` | 收集、连击、奖励次数、结清次数 |
| `hunger` `limit` `steps` `timeMs` | 饥饿计数、当前 L、步数、逻辑时间 |
| `lastDirection` | 上次方向，-1 表示没有 |
| `secondTurns` | 第一排记满后再入队的拐弯次数，最大 6 |
| `dead` `cause` | 是否结束和原因 |
| `randomState` `randomStream` | PCG32 状态。流必须是奇数 |
| `queue` `secondQueue` | 第一排输入方向，第二排随机方向 |
| `corners` `lights` `lightAge` `pending` | 拐角、场上光点、停留年龄、到期时间 |

`Copy` 复制地图、规则和这些列表。

分数约束：`score == collected + bonus - settleCost * settles`。未结束时 `limit == min(maximumLimit, initialLimit + collected / limitEvery)`。普通光点满足 `lights.Count + pending.Count == lightCount`。

## 规则

`Rules.Validate` 要求 `version == "rules-v1"`，各项正数，`maximumLimit` 在 `initialLimit` 和 32 之间，`lightStay >= 0`，`dualRow` 为 0 或 1。

`rules.json` 不写 `lightStay` 和 `dualRow` 时，反序列化得到类字段初值 0。

`GameRules.Standard`、`Hard`、`Extreme` 经 `ToRules()` 写入对应字段。`ToRules` 不改 `stepMs`，因此仍是默认 400。极限复制困难参数后把生命设为 1。

`GameDifficulty` 目前只有 `Hard = 3`。`FromDifficulty` 在其他值上返回标准。会话开局不走这个枚举，而走 `StartNewGame` 和 `StartNewGameForDifficulty`。

## 地图

`MapDefinition`：`id`、`name`、`version`、`difficulty`（默认 `"standard"`）、`rows`、`start`。

`IsOpen` 为范围内且不是 `#`。`IsSlide`、`IsHonestHint`、`IsFalseHint` 分别认 `~`、`o`、`x`。

`MapValidator.Validate(map, lightCount, official)`：行宽一致，字符只允许 `# . S ~ o x`，恰好一个 `S` 且与 `start` 相同，空地连通且多于光点数。`official` 为 true 时还必须是 21×21、起点 (11,11)、最长直线至少 7。地图目录加载启用地图时使用正式校验。

## 随机数

```csharp
public Pcg32(ulong seed, ulong stream)
public uint Next()
public int NextInt(int bound)
```

构造时把 stream 左移 1 位再或 1，保证为奇数。`NextInt` 拒绝有偏的取样区间。

## 摘要

`StateAudit.Validate` 检查上面的约束，包括第二排、停留年龄和分数公式。

`StateAudit.Fingerprint` 是状态的 SHA-256 十六进制小写字符串。它写入地图 id、版本、名称、行、起点，以及规则里的版本、生命、L、光点数、结清、饥饿、升级间隔、连击间隔、加速阈值、两个刷新间隔和 `stepMs`。它也写入位置、生命、死亡原因、分数公式里的各项计数、饥饿、L、步数、逻辑时间、上次方向、随机状态、第一排队列、拐角、普通光点和到期时间。随后再写入 `lightStay`、`dualRow`、`map.difficulty`、`secondTurns`、`secondQueue` 和 `lightAge`。

`FingerprintV1` 仍是加上这些字段之前的摘要。`RunRecord.Validate` 只在命令能重放出同一份完整状态时接受旧摘要。新保存的对局写入 `Fingerprint`。回放结束用 `StateAudit.Matches`，因此旧摘要和新摘要都能对上重放结果。

## 事件

```csharp
public sealed class GameEvent
{
    public readonly EventKind Kind;
    public readonly Cell From;
    public readonly Cell To;
    public readonly int Value;
}
```

`Damaged` 的 `Value` 是扣血后的生命，`To` 是被挡住的格子。`Collected` 的 `Value` 是这次加的分数，1 或 2。
