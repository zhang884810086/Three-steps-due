# Core 设计

Core 是三步棋的规则引擎，是整个游戏的"大脑"。它独立于 Unity，可独立编译、测试和使用。

## Core 的独立性

### 约束

✗ 禁止引用：
- `UnityEngine`
- `UnityEditor`
- 任何 Unity 相关命名空间

✓ 允许使用：
- .NET 标准库
- 第三方库（如 Newtonsoft.Json）
- 自定义工具库

### 验证机制

在构建时进行依赖检查：
```powershell
# Core 项目不应引用 Unity
dotnet build Core/SanBuQi.Core.csproj --no-restore
```

## 核心概念

### 游戏状态 (GameState)

```csharp
public class GameState
{
    // 位置
    public Vector2Int Position { get; set; }
    
    // 血量
    public int Health { get; set; }
    
    // 分数
    public int Score { get; set; }
    
    // 债务队列（拐弯时的消耗待摊）
    public Queue<int> DebtQueue { get; set; }
    
    // 光点系统
    public int LightPoints { get; set; }
    public int LastCollectStep { get; set; }  // 饥饿计算
    
    // 随机状态
    public Pcg32 RandomState { get; set; }
    
    // 时间（逻辑步数）
    public int LogicalStep { get; set; }
    
    // 地图
    public GameMap Map { get; set; }
}
```

### 玩家指令 (PlayerCommand)

```csharp
public enum PlayerCommand
{
    MoveUp,      // 向上移动
    MoveDown,    // 向下移动
    MoveLeft,    // 向左移动
    MoveRight,   // 向右移动
    Settle,      // 结清债务（空格）
    Pause,       // 暂停（Esc）
    NoOp         // 无操作
}
```

### 规则结算流程

```
PlayerCommand
    ↓
GameEngine.ExecuteStep(command)
    ├─ 验证移动合法性
    ├─ 更新位置
    ├─ 检查撞墙/饥饿
    ├─ 收集光点（结清债务）
    ├─ 更新债务队列
    ├─ 检查游戏结束
    └─ 返回新 GameState
```

## GameEngine - 唯一结算入口

```csharp
public class GameEngine
{
    /// 执行一步
    /// <param name="state">当前游戏状态</param>
    /// <param name="command">玩家指令</param>
    /// <returns>新的游戏状态</returns>
    public GameState ExecuteStep(GameState state, PlayerCommand command)
    {
        // 1. 验证
        if (!ValidateCommand(state, command))
            return state;  // 无效指令，返回原状态
        
        // 2. 执行移动
        var newState = state.Clone();
        newState.Position = CalculateNewPosition(state, command);
        
        // 3. 检查伤害
        newState = ApplyDamage(newState);
        
        // 4. 收集光点
        newState = CollectLightPoints(newState);
        
        // 5. 更新债务
        newState = UpdateDebtQueue(newState, command);
        
        // 6. 检查游戏结束
        if (newState.Health <= 0)
            newState.GameOver = true;
        
        return newState;
    }
}
```

## 关键规则

### 1. 移动与撞墙

- 每次移动一格（上下左右或对角）
- 撞到障碍物或边界 → 扣 1 血

### 2. 债务队列

- 初始值：L = 3
- 拐弯时入队：当前 L 值
- 每收集 10 个光点：L += 1，最多 6
- 结清：站在拐角上，消耗 5 分

```csharp
// 债务更新逻辑
if (HasTurned(previousDirection, currentDirection))
{
    debtQueue.Enqueue(currentL);
}

if (command == PlayerCommand.Settle && CanSettle(state))
{
    var cost = debtQueue.Dequeue();  // 每次消耗队头债务
    state.Score -= 5;  // 结清消耗 5 分
}
```

### 3. 光点收集

- 场上最多 8 个光点（包括等待队列）
- 刷新间隔：0.5s → 0.3s（第 20 个后固定）
- 收集 + 分数 = 债务减少

### 4. 饥饿机制

- 30 步无收集 → 扣 1 血并清除所有债务
- 重置计数器

## 随机数生成 (Pcg32)

使用 PCG32 算法确保：
- 无偏随机分布
- 完全可重现（同种子 = 同序列）
- 高性能

```csharp
public class Pcg32
{
    private ulong _state;
    private ulong _inc;
    
    public Pcg32(ulong seed, ulong stream = 1)
    {
        _inc = (stream << 1) | 1;
        _state = seed + _inc;
        Next();  // Warm-up
    }
    
    public uint Next()
    {
        ulong oldstate = _state;
        _state = oldstate * 6364136223846793005UL + _inc;
        uint xorshifted = (uint)(((oldstate >> 18) ^ oldstate) >> 27);
        uint rot = (uint)(oldstate >> 59);
        return (xorshifted >> (int)rot) | (xorshifted << (int)(32 - rot));
    }
    
    public int NextInt(int min, int max)
    {
        var range = (ulong)(max - min);
        var random = Next();
        return (int)(min + (random % range));
    }
}
```

## 状态审计 (StateAudit)

验证游戏状态的合法性：

```csharp
public class StateAudit
{
    public static bool ValidateState(GameState state)
    {
        // 1. 位置在地图范围内
        if (!state.Map.IsWalkable(state.Position))
            return false;
        
        // 2. 血量在 0-5 之间
        if (state.Health < 0 || state.Health > 5)
            return false;
        
        // 3. 债务队列不超过 6 个
        if (state.DebtQueue.Count > 6)
            return false;
        
        // 4. 分数非负
        if (state.Score < 0)
            return false;
        
        // ... 更多验证
        
        return true;
    }
}
```

## 地图验证 (MapValidator)

```csharp
public class MapValidator
{
    /// <summary>
    /// 验证地图合法性
    /// </summary>
    public static bool ValidateMap(GameMap map)
    {
        // 1. 大小 21×21
        if (map.Width != 21 || map.Height != 21)
            return false;
        
        // 2. 起点 (11, 11) 无障碍
        if (!map.IsWalkable(new Vector2Int(11, 11)))
            return false;
        
        // 3. 空地连通性
        if (!IsConnected(map))
            return false;
        
        // 4. 至少 7 格连直线
        if (GetLongestLine(map) < 7)
            return false;
        
        return true;
    }
}
```

## 确定性与回放

### 回放机制

```csharp
// 记录：操作序列 + 初始种子
public class ReplayData
{
    public ulong InitialRandomSeed { get; set; }
    public GameMap InitialMap { get; set; }
    public List<PlayerCommand> Commands { get; set; }
}

// 回放：重现完全相同的游戏过程
public List<GameState> Replay(ReplayData replay)
{
    var engine = new GameEngine();
    var state = InitializeGame(replay.InitialMap, replay.InitialRandomSeed);
    var states = new List<GameState> { state };
    
    foreach (var command in replay.Commands)
    {
        state = engine.ExecuteStep(state, command);
        states.Add(state);
    }
    
    return states;
}
```

### 确定性保证

- ✓ 同种子产生同地图
- ✓ 同指令序列产生同状态序列
- ✓ 每步结果取决于：当前状态 + 指令
- ✓ 无浮点数、无时间戳、无随机库依赖

## 单元测试覆盖

Core 模块有 31 项 EditMode 测试：

| 测试类别 | 数量 | 覆盖 |
|---------|------|------|
| 规则结算 | 12 | 移动、伤害、收集 |
| 债务系统 | 5 | 入队、出队、结清 |
| 随机数 | 3 | PCG32 分布、种子 |
| 地图验证 | 4 | 合法性、连通性 |
| 状态审计 | 4 | 边界条件、恢复 |
| 回放验证 | 3 | 确定性、隔离 |

## 性能指标

| 指标 | 值 | 说明 |
|------|-----|------|
| 单步耗时 | < 0.1ms | 包含所有规则计算 |
| 内存占用 | ~ 100KB | 单个 GameState |
| 状态验证耗时 | < 0.05ms | StateAudit |

---

**最后更新**：2026-11-19
