# Core 设计

规则实现是 Unity 程序集 `SanBuQi.Core`，源文件在 `Unity/Assets/SanBuQi/Runtime/Core/`。`SanBuQi.Core.asmdef` 关闭引擎引用。仓库根下的 `Core/` 只有说明，没有独立 csproj。

## 入口

`GameEngine` 是静态类。

- `CreateGame` 校验规则和地图，重抽滑格，放满初始光点。
- `Step` 是唯一正式单步。它复制状态，拒绝非法命令，然后按「到期光点、主动位移、必要时推移、入队、步末」结算。
- `GetAvailableActions` 和 `Rejection` 与 `Step` 使用同一套合法性。
- 预判、仿真和回放都调用 `Step`。旧回放对不上摘要时才调用 `StepLegacyReplay`。

没有 `PlayerCommand`，也没有会改写传入状态的 `ExecuteStep`。

## 确定性

光点、第二排方向和开局滑格都读 `GameState` 里的 PCG32。相同地图、规则、种子和命令序列得到相同状态。拒绝的命令不推进随机数。

`Pcg32` 是 PCG XSH-RR 64/32。`NextInt` 去掉有偏区间。流在构造时被强制为奇数，`StateAudit` 也要求流为奇数。

## 状态所有权

`GameState.Copy` 复制地图、规则和列表。`Step` 不修改调用方持有的对象。会话把正式状态放在 `GameSession` 里，对外只给副本。

地图副本可以被本局改写：滑格重抽，菱形被吃掉后变成 `.`。内容目录里的 JSON 不跟着改。

## 难度

`Rules` 是一局的数值。标准局使用内容里的 `rules.json`。`GameRules.Hard` 和 `GameRules.Extreme` 在开局时转成 `Rules`。极限复制困难参数，只把生命改为 1。

`dualRow` 和 `lightStay` 是规则字段，不是另一套结算函数。标准为 0。困难和极限打开第二排，并把停留步数设为 20。

## 校验和摘要

`MapValidator` 检查字符、单一起点、连通性；正式图还检查 21×21、起点和七格直线。

`StateAudit.Validate` 检查分数公式、队列、第二排、光点总数和停留年龄。`Fingerprint` 供新存档和回放比对，并覆盖停留步数、第二排、地图难度和光点年龄。`FingerprintV1` 保留旧字节，只在重放结果一致时接受。字段列表见 [规则引擎 API](../API/规则引擎API.md)。

## 测试

EditMode 用例在 `Unity/Assets/SanBuQi/Tests/EditMode/GameTests.cs`，当前 51 个 `[Test]`。仿真直接编译这些 Runtime 源文件，见 `Tools/Simulation/Program.cs`。
