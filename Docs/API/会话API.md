# 会话 API

命名空间 `SanBuQi.Application`。会话实现在 `Unity/Assets/SanBuQi/Runtime/Application/GameSession.cs` 和 `GameSession.Replay.cs`。规则调用的是 `GameEngine.Step`，没有 `ExecuteCommand(PlayerCommand)`。

## 模式

```csharp
public enum SessionMode { Menu, Playing, Paused, Finished, Replay, ReplayFinished }
public enum ReplayOrigin { Library, Leaderboard, Result }
```

`GameSession` 独占正式状态。`Snapshot` 返回副本。表现层播完动画后调用 `CompletePresentation`，在此之前 `CanAcceptInput` 为 false。

## 开局

```csharp
public void StartNewGame()
public void StartNewGameForDifficulty(string difficulty)
public void StartDeveloperGame(MapDefinition map, ulong seed)
public void StartTutorial(TutorialPart part)
public void ContinueGame()
public void StartWeekly(WeeklyBoard data, string mode)
```

`StartNewGame` 用构造时传入的规则（内容里的 `rules.json`），并从标准池抽图。

`StartNewGameForDifficulty("hard")` 使用 `GameRules.Hard` 和困难池。`"extreme"` 使用 `GameRules.Extreme` 和同一困难池。其他字符串按该难度名滤地图，规则仍用构造时的标准规则。

选图随机流是 `Pcg32(seed, 11)`，局内种子流是 `Pcg32(seed, 29)`。两者和光点随机流分开。继续游戏读取 `run.json`，已死亡的存档会改为补写成绩并拒绝继续。

## 操作和回放

```csharp
public StepResult Submit(GameCommand command)
public StepResult Submit(GameCommand command, bool saveDuringPresentation)
public bool SavingStep { get; }
public bool SaveReplay()
public void DeleteReplay(int index)
public List<ReplayPick> ListReplays()
public void StartReplay(int index = 0)
public void StartLeaderboardReplay(string runId)
public StepResult AdvanceReplay()
public bool RewindReplay()
public bool JumpToDamage(bool forward)
public bool StartDeathReview()
public void ReturnToResult()
public void RestartCurrentReplay()
```

`Submit` 只在对局中且没有表现锁时结算。接受后把命令记入 `RunRecord`，更新 `finalHash`。单参数调用同步保存。游戏界面传入 `saveDuringPresentation: true`，普通走步在后台写入独立快照。动画结束后若 `SavingStep` 仍为真，界面逐帧等待。调用 `CompletePresentation` 确认写入结果后才放开输入。失败通过 `Notice` 提示，下一步仍保存完整进度。暂停、返回菜单、切换对局和销毁表现层时会等本次写入结束。第 1000 步和死亡步同步保存，只有需要结算的排位局才在保存时读榜。回放播放期间不写对局进度和成绩。

`SaveReplay` 把当前对局插到回放库最前。库最多 30 条，并另写一份最新的 `replay.json`。正在看回放时返回 false。

回放从初始状态逐步调用 `GameEngine.Step`。早期记录没有光点年龄时，若结果对不上摘要，会改用 `StepLegacyReplay` 再索引一次。播完或索引完时用 `StateAudit.Matches`：新摘要和旧摘要都可以。对不上则停止，并标明回放无效。加载时如果存的是旧摘要，还会重放命令，确认停留、第二排和光点年龄没有被改坏。

扣血跳转停在发生伤害的那一步之前。结算页可以回看致死一步，再回到原来的结算，不把这次回看写成回放库。

## 排行榜和周榜

```csharp
public List<RankMap> RankedMaps()
public List<RankRow> RankRows()
public void RefreshPublicRanks(Action changed)
public string RankMode { get; set; }   // 默认 "hard"
public string RankBoard { get; set; }  // 默认 Rankings.Score
```

只有地图 `difficulty == "hard"` 的对局入榜。`Rankings.ModeOf` 在初始生命不超过 1 时记 `"extreme"`，否则 `"hard"`。三块榜是 `"score"`、`"steps"`、`"window"`。死亡写入分数榜和步数榜；步数不超过 1000 时也写入窗口榜。活着正好走到 1000 步时写入窗口榜。每块榜本地最多 100 条。

Steam 榜名是 `sbq_{mode}_{mapId}_{board}`。下载前 100 名，30 分钟内不重复请求；失败后 5 分钟内也不请求。标准局不入这些榜。

周榜由 `IWeeklyRanks` 承担。`StartWeekly` 按服务端给出的地图 id、种子和难度开局，地图必须属于困难池。客户端行为还见 `WeeklyRanks.cs` 和 `Tools/WeeklyRanks/README.md`。

## 仓库接口

`IGameRepository` 的实现是 `FileRepository`。文件名见 [存档格式](存档格式.md)。

`IPlatformServices` 提供账号、覆盖层、排行榜下载和成就上报。本地构建不要求 Steam。成就 id 在 `Achievements` 中，和 Steamworks 后台的 API Name 一致，游戏不会自己创建成就。
