# 会话 API

GameSession 会话管理的完整 API 文档。

## 核心接口

### IGameSession

```csharp
public interface IGameSession
{
    // ==================== 状态 ====================
    
    /// 获取当前游戏状态
    GameState CurrentState { get; }
    
    /// 游戏是否正在进行
    bool IsPlaying { get; }
    
    /// 游戏是否已结束
    bool IsGameOver { get; }
    
    // ==================== 操作 ====================
    
    /// 执行一步
    void ExecuteCommand(PlayerCommand command);
    
    /// 暂停游戏
    void Pause();
    
    /// 恢复游戏
    void Resume();
    
    /// 退出游戏
    void Quit();
    
    // ==================== 存档 ====================
    
    /// 保存当前游戏
    void SaveGame();
    
    /// 加载已保存的游戏
    void LoadGame();
    
    /// 检查是否有已保存游戏
    bool HasSavedGame { get; }
    
    // ==================== 回放 ====================
    
    /// 保存回放
    void SaveReplay();
    
    /// 加载回放
    void LoadReplay(ReplayData replay);
    
    // ==================== 事件 ====================
    
    /// 状态改变事件
    event Action<GameState> StateChanged;
    
    /// 游戏结束事件
    event Action<GameOverReason> GameOver;
    
    /// 分数更新事件
    event Action<int> ScoreUpdated;
    
    /// 血量更新事件
    event Action<int> HealthChanged;
}
```

## 会话生命周期

```
[Idle]
  ↓ StartGame(mapId)
[Playing] ← ↓ ExecuteCommand()
  ├─ → Pause()
  │ [Paused] ← → Resume()
  │
  ├─ → SaveGame()
  │ [Saved]
  │
  └─ → (游戏结束)
     [GameOver]
       ↓ ClearSession()
     [Idle]
```

## 事件系统

### 事件注册

```csharp
var session = new GameSession();

// 订阅状态改变
session.StateChanged += (state) =>
{
    Debug.Log($"Position: {state.Position}");
    Debug.Log($"Score: {state.Score}");
};

// 订阅游戏结束
session.GameOver += (reason) =>
{
    Debug.Log($"Game Over: {reason}");
};

// 订阅分数更新
session.ScoreUpdated += (score) =>
{
    Debug.Log($"Score: {score}");
};

// 订阅血量更新
session.HealthChanged += (health) =>
{
    Debug.Log($"Health: {health}");
};
```

### 事件隔离

```csharp
// ✓ 正确：传递状态快照
public class GameStateSnapshot
{
    public Vector2Int Position { get; }
    public int Score { get; }
    public int Health { get; }
    // 只读，无法修改
}

// 发出事件
StateChanged?.Invoke(state.ToSnapshot());
```

## 地图管理

### MapCatalog

```csharp
public class MapCatalog
{
    /// 获取启用的地图列表
    public List<int> GetEnabledMaps()
    
    /// 随机选择一张地图
    public GameMap SelectRandomMap(Pcg32 random)
    
    /// 加载指定地图
    public GameMap LoadMap(int mapId)
    
    /// 检查地图是否启用
    public bool IsMapEnabled(int mapId)
}
```

## 存档管理

### SaveData

```csharp
public class SaveData
{
    // 游戏状态
    public GameState GameState { get; set; }
    
    // 时间戳
    public DateTime SavedAt { get; set; }
    
    // 玩家信息
    public string AccountId { get; set; }
    
    // 地图信息
    public int MapId { get; set; }
    
    // 验证校验和
    public string Checksum { get; set; }
}

// 保存/加载
public class SaveManager
{
    public void SaveGame(string path, SaveData data);
    public SaveData LoadGame(string path);
}
```

## 回放系统

### 回放管理

```csharp
public class ReplayManager
{
    /// 记录操作
    public void RecordCommand(PlayerCommand command);
    
    /// 获取回放数据
    public ReplayData GetReplayData();
    
    /// 播放回放
    public IEnumerator PlayReplay(ReplayData replay);
    
    /// 导出回放为 JSON
    public string ExportReplayJson();
    
    /// 导入回放从 JSON
    public ReplayData ImportReplayJson(string json);
}
```

### 回放播放

```csharp
var replayManager = new ReplayManager();
var replay = session.GetReplayData();

// 方式 1: 逐步播放
foreach (var state in replayManager.PlayReplay(replay))
{
    // 每一步
    Render(state);
}

// 方式 2: 快进到特定步骤
var finalState = replayManager.PlayReplayTo(replay, stepNumber: 100);
```

## 账户系统

### Account

```csharp
public class Account
{
    /// 账户 ID（唯一）
    public string AccountId { get; }
    
    /// 最高分
    public int HighScore { get; set; }
    
    /// 最高分对应的地图
    public int HighScoreMapId { get; set; }
    
    /// 最高分对应的回放
    public ReplayData HighScoreReplay { get; set; }
    
    /// 统计：总游戏数
    public int TotalGames { get; }
    
    /// 统计：总死亡数
    public int TotalDeaths { get; }
    
    /// 统计：平均分数
    public double AverageScore { get; }
}

public class AccountManager
{
    public Account GetCurrentAccount();
    public void SaveAccount(Account account);
    public List<Account> GetAllAccounts();
}
```

## 设置管理

### GameSettings

```csharp
public class GameSettings
{
    /// 音量（0-100）
    public int MasterVolume { get; set; }
    
    /// 音效音量（0-100）
    public int SFXVolume { get; set; }
    
    /// 反馈强度（0-100）
    public int FeedbackIntensity { get; set; }
    
    /// 窗口模式
    public FullscreenMode FullscreenMode { get; set; }
    
    /// 分辨率
    public Resolution Resolution { get; set; }
    
    /// 按键绑定
    public Dictionary<PlayerCommand, KeyCode> KeyBindings { get; set; }
}

public class SettingsManager
{
    public GameSettings LoadSettings();
    public void SaveSettings(GameSettings settings);
    public void ResetSettings();
}
```

## 平台适配

### IPlatform

```csharp
public interface IPlatform
{
    /// 初始化平台
    void Initialize();
    
    /// 获取账户 ID
    string GetAccountId();
    
    /// 保存数据
    void SaveData(string path, byte[] data);
    
    /// 加载数据
    byte[] LoadData(string path);
    
    /// 检查文件是否存在
    bool FileExists(string path);
    
    /// 删除文件
    void DeleteFile(string path);
    
    /// 获取存储路径
    string GetStoragePath();
}
```

## 错误处理

### 异常

```csharp
public class GameSessionException : Exception
{
    // 会话相关异常
}

public class SaveGameException : GameSessionException
{
    // 保存失败
}

public class LoadGameException : GameSessionException
{
    // 加载失败
}

// 使用
try
{
    session.SaveGame();
}
catch (SaveGameException ex)
{
    Debug.LogError($"Save failed: {ex.Message}");
}
```

## 示例代码

### 基本流程

```csharp
// 创建会话
var session = new GameSession();

// 订阅事件
session.StateChanged += (state) =>
{
    Debug.Log($"Position: {state.Position}, Score: {state.Score}");
};

session.GameOver += (reason) =>
{
    Debug.Log($"Game Over: {reason}");
    ShowGameOverScreen();
};

// 开始游戏
session.StartGame(mapId: 1);

// 执行操作
session.ExecuteCommand(PlayerCommand.MoveUp);
session.ExecuteCommand(PlayerCommand.MoveRight);
session.ExecuteCommand(PlayerCommand.Settle);

// 保存游戏
session.SaveGame();

// 检查最高分
var account = AccountManager.GetCurrentAccount();
if (session.CurrentState.Score > account.HighScore)
{
    account.HighScore = session.CurrentState.Score;
    AccountManager.SaveAccount(account);
}
```

### 续局

```csharp
var session = new GameSession();

if (session.HasSavedGame)
{
    // 恢复之前的游戏
    session.LoadGame();
}
else
{
    // 开始新游戏
    session.StartGame();
}
```

### 回放

```csharp
var replayManager = new ReplayManager();
var replay = session.GetReplayData();

// 保存回放
var json = replayManager.ExportReplayJson();
File.WriteAllText("replay.json", json);

// 加载回放
var loadedReplay = replayManager.ImportReplayJson(json);
session.LoadReplay(loadedReplay);
```

## 性能特性

| 操作 | 时间 | 说明 |
|------|------|------|
| ExecuteCommand | < 1ms | 规则计算 |
| SaveGame | < 100ms | 文件 I/O |
| LoadGame | < 100ms | 文件 I/O |
| SelectRandomMap | < 1ms | 地图选择 |

---

**最后更新**：2026-11-19
