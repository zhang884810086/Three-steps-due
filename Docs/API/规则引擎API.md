# 规则引擎 API

GameEngine 规则结算的完整 API 文档。

## 核心接口

### GameEngine.ExecuteStep()

```csharp
/// <summary>
/// 执行一步游戏逻辑
/// </summary>
/// <param name="state">当前游戏状态</param>
/// <param name="command">玩家指令</param>
/// <returns>新的游戏状态</returns>
public GameState ExecuteStep(GameState state, PlayerCommand command)
```

**参数**：
- `state: GameState` — 当前游戏状态（不会被修改）
- `command: PlayerCommand` — 玩家指令（枚举值）

**返回值**：
- `GameState` — 新状态（新实例）

**异常**：
- `ArgumentNullException` — 状态为 null
- `InvalidOperationException` — 游戏已结束

**示例**：
```csharp
var engine = new GameEngine();
var state = InitializeGame();
var newState = engine.ExecuteStep(state, PlayerCommand.MoveUp);
```

## 状态结构

### GameState

```csharp
public class GameState
{
    // 位置
    public Vector2Int Position { get; set; }
    
    // 血量（0-5）
    public int Health { get; set; }
    
    // 分数（非负）
    public int Score { get; set; }
    
    // 债务队列（最多 6 个）
    public Queue<int> DebtQueue { get; set; }
    
    // 当前 L 值（3-6）
    public int CurrentL { get; set; }
    
    // 光点相关
    public int LightPointsOnField { get; set; }
    public int LastCollectStep { get; set; }  // 饥饿计算
    
    // 随机状态
    public Pcg32 RandomState { get; set; }
    
    // 时间
    public int LogicalStep { get; set; }
    
    // 地图
    public GameMap Map { get; set; }
    
    // 游戏结束标志
    public bool IsGameOver { get; set; }
    
    // 结束原因
    public GameOverReason GameOverReason { get; set; }
    
    // 最后执行的指令
    public PlayerCommand LastCommand { get; set; }
    
    // 前一个方向（用于拐弯检测）
    public Direction? PreviousDirection { get; set; }
}
```

### PlayerCommand（枚举）

```csharp
public enum PlayerCommand
{
    MoveUp,      // 向上移动
    MoveDown,    // 向下移动
    MoveLeft,    // 向左移动
    MoveRight,   // 向右移动
    Settle,      // 结清债务（空格）
    Pause,       // 暂停（Esc）
    NoOp         // 无操作（帧内重复等）
}
```

### GameMap

```csharp
public class GameMap
{
    public int Width { get; } = 21;
    public int Height { get; } = 21;
    
    // 获取格子类型
    public CellType GetCell(Vector2Int position)
    
    // 检查可行性
    public bool IsWalkable(Vector2Int position)
    
    // 检查光点
    public bool HasLightPoint(Vector2Int position)
}
```

## 操作规则

### 移动规则

```csharp
// 合法方向（8 方向）
public static bool IsValidMove(Vector2Int from, Vector2Int to)
{
    var dx = Math.Abs(to.x - from.x);
    var dy = Math.Abs(to.y - from.y);
    
    // 相邻一格
    return (dx <= 1 && dy <= 1) && !(dx == 0 && dy == 0);
}
```

### 伤害检测

```csharp
// 移动到的格子是否扣血
public bool CausesDamage(Vector2Int position, GameMap map)
{
    // 障碍物
    if (!map.IsWalkable(position)) return true;
    
    // 特殊格子（四方向均为障碍）
    if (map.GetCell(position) == CellType.DamageAll) return true;
    
    return false;
}
```

### 债务系统

```csharp
// 检测拐弯
public bool HasTurned(Direction? prev, Direction current)
{
    return prev != null && prev != current;
}

// 检查是否在拐角（可结清）
public bool CanSettle(GameState state)
{
    // 债务不为空
    if (state.DebtQueue.Count == 0) return false;
    
    // 分数足够
    if (state.Score < 5) return false;
    
    // 检查拐角标记
    return state.LastTurn;  // 上一步是否拐弯
}

// 结清债务
public void SettleDebt(GameState state)
{
    if (state.DebtQueue.Count > 0)
    {
        state.DebtQueue.Dequeue();
        state.Score -= 5;
    }
}
```

### 光点系统

```csharp
// 收集光点
public void CollectLightPoint(GameState state)
{
    state.Score += 1;
    
    // 每 10 个提升 L
    if (state.Score % 10 == 0 && state.CurrentL < 6)
    {
        state.CurrentL += 1;
    }
    
    // 重置饥饿计数
    state.LastCollectStep = state.LogicalStep;
}

// 检查饥饿
public bool IsStarving(GameState state)
{
    return (state.LogicalStep - state.LastCollectStep) >= 30;
}
```

## 验证接口

### StateAudit

```csharp
public static class StateAudit
{
    /// <summary>
    /// 验证游戏状态的合法性
    /// </summary>
    public static bool ValidateState(GameState state)
    {
        // 检查边界条件
        return CheckPosition(state) &&
               CheckHealth(state) &&
               CheckScore(state) &&
               CheckDebtQueue(state) &&
               CheckRandomState(state);
    }
    
    /// <summary>
    /// 获取验证失败的详细原因
    /// </summary>
    public static string GetValidationError(GameState state)
}
```

### MapValidator

```csharp
public static class MapValidator
{
    /// <summary>
    /// 验证地图合法性
    /// </summary>
    public static bool ValidateMap(GameMap map)
    {
        return CheckSize(map) &&
               CheckStartPoint(map) &&
               CheckConnectivity(map) &&
               CheckLongestLine(map);
    }
}
```

## 回放接口

### ReplayData

```csharp
public class ReplayData
{
    // 初始种子
    public ulong InitialRandomSeed { get; set; }
    
    // 初始地图
    public GameMap InitialMap { get; set; }
    
    // 操作序列
    public List<PlayerCommand> Commands { get; set; }
    
    // 时间戳
    public DateTime RecordedAt { get; set; }
    
    // 最终分数
    public int FinalScore { get; set; }
}

// 回放方法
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

## 错误处理

### GameOverReason（枚举）

```csharp
public enum GameOverReason
{
    HealthZero,      // 血量耗尽
    Starvation,      // 饥饿致死
    Collision,       // 撞墙致死
    ManualQuit       // 玩家主动退出
}
```

### 异常处理

```csharp
try
{
    var newState = engine.ExecuteStep(state, command);
}
catch (ArgumentNullException ex)
{
    // 处理无效参数
    Log.Error($"Invalid parameter: {ex.Message}");
}
catch (InvalidOperationException ex)
{
    // 处理游戏已结束
    Log.Error($"Game already over: {ex.Message}");
}
```

## 性能特性

| 操作 | 时间复杂度 | 空间复杂度 |
|------|-----------|-----------|
| ExecuteStep | O(1) | O(1) |
| ValidateState | O(1) | O(1) |
| ValidateMap | O(n) | O(n) |
| Replay | O(m) | O(m) |

其中 n = 地图大小，m = 命令数量

## 版本兼容性

### v1.0.0

首个稳定版本，API 冻结。

### 向后兼容性

- GameState 字段添加：✓ 兼容（新字段有默认值）
- GameState 字段移除：✗ 破坏性变更
- 规则逻辑变更：✗ 破坏性变更（会影响回放）

---

**最后更新**：2026-11-19
