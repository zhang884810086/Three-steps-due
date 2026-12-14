using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SanBuQi.Core;

namespace SanBuQi.Application
{
    public sealed partial class GameSession
    {
        private readonly MapCatalog catalog;
        private readonly Rules rules;
        private readonly IGameRepository repository;
        private readonly IPlatformServices platform;
        private Pcg32 mapRandom;
        private Pcg32 seedRandom;
        private RunRecord run;
        private RunRecord replay;
        private TutorialLesson tutorial;
        private GameState state;
        private bool presenting;
        private Task pendingSave;
        public bool SavingStep => pendingSave != null && !pendingSave.IsCompleted;
        private int replayIndex;
        private bool windowRecorded;
        private bool rankRequest;
        private PublicBoardFile publicBoards;
        public string RankMode { get; set; } = "hard";
        public string RankMapId { get; set; }
        public string RankBoard { get; set; } = Rankings.Score;
        public List<string> RankNotes { get; } = new List<string>();
        public string RankStatus { get; private set; } = "";
        private bool replayPlaying = true;
        private SessionMode resumeMode;
        public SessionMode Mode { get; private set; } = SessionMode.Menu;
        public string Notice { get; private set; } = "";
        public GameState Snapshot => state?.Copy();
        public Rules Rules => state != null && Mode != SessionMode.Menu ? state.rules.Copy() : rules.Copy();
        public bool HasRun { get; private set; }
        public bool HasReplay => repository.HasReplay;
        public TutorialPart? ActiveTutorial => tutorial?.Part;
        public int TutorialStep => tutorial?.Step ?? 0;
        public GameCommand? TutorialCommand => tutorial?.NextCommand;
        public bool IsReplay => replay != null;
        public bool ReplayPlaying => replayPlaying;
        public int ReplayLength => replay == null ? 0 : replay.commands.Count;
        public bool TryReadReplay(out string mapName, out int score, out int steps)
        {
            mapName = "";
            score = 0;
            steps = 0;
            if (!repository.HasReplay) return false;
            try
            {
                RunRecord saved = repository.LoadReplay();
                if (saved.current == null || saved.current.map == null) return false;
                mapName = saved.current.map.name ?? "";
                score = saved.current.score;
                steps = saved.current.steps;
                return true;
            }
            catch (Exception error) when (error is System.IO.InvalidDataException || error is System.IO.IOException || error is ArgumentException)
            {
                return false;
            }
        }
        public int BestScore { get; private set; }
        public bool CanAcceptInput => Mode == SessionMode.Playing && !presenting;

        public GameSession(MapCatalog catalog, Rules rules, IGameRepository repository, ulong seed, IPlatformServices platform = null)
        {
            this.catalog = catalog; this.rules = rules.Copy(); this.repository = repository; this.platform = platform;
            mapRandom = new Pcg32(seed, 11);
            seedRandom = new Pcg32(seed, 29);
            TryPersist(() => BestScore = repository.LoadProfile().BestScore);
            HasRun = repository.HasRun;
            if (HasRun) TryPersist(() => {
                RunRecord saved = repository.LoadRun();
                saved.Validate(); HasRun = !saved.current.dead;
                if (saved.current.dead) SaveFinishedScore(saved);
            });
        }

        public void StartNewGame()
        {
            MapDefinition map = catalog.SelectForDifficulty(ref mapRandom, "standard");
            ulong seed = ((ulong)seedRandom.Next() << 32) | seedRandom.Next();
            Start(map, rules, seed);
        }

        /// <summary>
        /// 为指定难度开始新局游戏
        /// </summary>
        public void StartNewGameForDifficulty(string difficulty)
        {
            string pool = difficulty == "extreme" ? "hard" : difficulty;
            MapDefinition map = catalog.SelectForDifficulty(ref mapRandom, pool);
            ulong seed = ((ulong)seedRandom.Next() << 32) | seedRandom.Next();
            Rules selected = difficulty == "extreme" ? GameRules.Extreme.ToRules()
                : difficulty == "hard" ? GameRules.Hard.ToRules() : rules;
            Start(map, selected, seed);
        }

        public void StartDeveloperGame(MapDefinition map, ulong seed) => Start(map, rules, seed);

        public void StartTutorial(TutorialPart part)
        {
            FinishPendingSave();
            var lesson = new TutorialLesson(part);
            state = lesson.Prepare();
            tutorial = lesson;
            run = null; ClearReplay(); presenting = false; Notice = "";
            Mode = SessionMode.Playing;
        }

        private void Start(MapDefinition map, Rules selected, ulong seed, string weeklyToken=null, long weeklyEnds=0)
        {
            FinishPendingSave();
            state = GameEngine.CreateGame(map, selected, seed);
            run = new RunRecord { weeklyToken=weeklyToken, weeklyEnds=weeklyEnds, runId = Guid.NewGuid().ToString("N"), initial = state.Copy(),
                current = state, finalHash = StateAudit.Fingerprint(state) };
            ClearReplay(); tutorial = null; presenting = false; Notice = ""; Mode = SessionMode.Playing; HasRun = true;
            windowRecorded = false;
            RankNotes.Clear();
            PersistRun();
        }

        public void ContinueGame()
        {
            FinishPendingSave();
            RunRecord loaded = repository.LoadRun();
            loaded.Validate();
            if (loaded.current.dead) throw new InvalidOperationException("上一局已经结束了，请开一局新的。");
            run = loaded.Copy(); state = loaded.current.Copy(); ClearReplay(); tutorial = null; presenting = false;
            Notice = repository.Notice; Mode = SessionMode.Playing;
            windowRecorded = loaded.current.steps >= Rankings.Window;
            RankNotes.Clear();
            OfferAchievements();
        }

        public StepResult Submit(GameCommand command) => Submit(command, saveDuringPresentation: false);

        public StepResult Submit(GameCommand command, bool saveDuringPresentation)
        {
            if (!CanAcceptInput) return null;
            if (tutorial != null) return SubmitTutorial(command);
            StepResult result = GameEngine.Step(state, command);
            if (!result.Accepted) { Notice = result.Reason; return result; }
            Notice = "";
            state = result.State.Copy();
            run.commands.Add(command);
            // 引擎每步返回新对象，外部拿到的 StepResult 与会话状态隔离。
            run.current = state; run.finalHash = StateAudit.Fingerprint(state);
            presenting = true;
            if (saveDuringPresentation && !state.dead && state.steps != Rankings.Window)
            {
                // 只让后台线程接触独立快照。输入解锁前等待这一份写完，不排队也不跳步。
                RunRecord snapshot = run.Copy();
                pendingSave = Task.Run(() => repository.SaveRun(snapshot));
            }
            else PersistRun();
            OfferAchievements();
            if (state.dead)
            {
                if (WeeklyGame && state.score > 0 && Weekly != null) TryPersist(() => Weekly.Queue(run));
                Mode = SessionMode.Finished;
                HasRun = false;
            }
            return result;
        }

        private StepResult SubmitTutorial(GameCommand command)
        {
            StepResult result = tutorial.Submit(state, command);
            if (result == null) return null;
            if (result.Accepted)
            {
                state = result.State.Copy();
                presenting = true;
            }
            if (tutorial.Complete) Mode = SessionMode.Finished;
            return result;
        }

        private void FinishPendingSave()
        {
            Task save = pendingSave;
            if (save == null) return;
            pendingSave = null;
            TryPersist(() => save.GetAwaiter().GetResult());
        }

        public void CompletePresentation()
        {
            FinishPendingSave();
            presenting = false;
        }

        public void Pause()
        {
            FinishPendingSave();
            bool tutorialResult = tutorial != null && Mode == SessionMode.Finished;
            if (Mode != SessionMode.Playing && Mode != SessionMode.Replay && Mode != SessionMode.ReplayFinished && !tutorialResult) return;
            resumeMode = Mode; Mode = SessionMode.Paused;
        }

        public void Resume() { if (Mode == SessionMode.Paused) Mode = resumeMode; }

        public void ReturnToMenu()
        {
            FinishPendingSave();
            if (Mode != SessionMode.Menu && run != null && replay == null) PersistRun();
            ClearReplay();
            tutorial = null;
            replayIndex = 0;
            replayPlaying = false;
            presenting = false;
            Mode = SessionMode.Menu;
        }

        public bool RankingReplay => ReplaySource == ReplayOrigin.Leaderboard;

        // 回放时没有可保存的对局。返回值说明这次有没有真的写进回放槽。
        public bool SaveReplay()
        {
            if (run == null || replay != null) return false;
            Notice = "";
            TryPersist(() => repository.SaveReplay(run.Copy()));
            return Notice.Length == 0;
        }

        public void DeleteReplay(int index)
        {
            Notice = "";
            TryPersist(() => repository.DeleteReplay(index));
        }

        public void SetReplayPlaying(bool playing) { replayPlaying = playing; }

        public System.Collections.Generic.List<ReplayPick> ListReplays()
        {
            var picks = new System.Collections.Generic.List<ReplayPick>();
            System.Collections.Generic.IReadOnlyList<RunRecord> records = repository.LoadReplays();
            for (int i = 0; i < records.Count; i++)
            {
                GameState current = records[i].current;
                if (current == null || current.map == null) continue;
                picks.Add(new ReplayPick {
                    Index = i, MapName = current.map.name ?? "", Score = current.score, Steps = current.steps, Map = current.map
                });
            }
            return picks;
        }

        public void StartReplay(int index = 0)
        {
            System.Collections.Generic.IReadOnlyList<RunRecord> records = repository.LoadReplays();
            if (index < 0 || index >= records.Count) throw new InvalidOperationException("没有这份回放。");
            BeginReplay(records[index].Copy(), ReplayOrigin.Library);
        }

        public void StartLeaderboardReplay(string runId)
        {
            RunRecord record = Rankings.Replay(repository.LoadLeaderboard(), RankMode, RankMapId, RankBoard, runId);
            if (record == null) throw new InvalidOperationException("没有这份回放。");
            BeginReplay(record.Copy(), ReplayOrigin.Leaderboard);
        }

        private void BeginReplay(RunRecord record, ReplayOrigin origin)
        {
            FinishPendingSave();
            ClearReplay();
            tutorial = null;
            replay = record;
            ReplaySource = origin;
            scanState = record.initial.Copy();
            state = replay.initial.Copy();
            replayIndex = 0;
            replayPlaying = true;
            presenting = false;
            Notice = repository.Notice;
            Mode = SessionMode.Replay;
        }

        public List<RankMap> RankedMaps()
        {
            var maps = new List<RankMap>();
            foreach (MapDefinition map in catalog.GetMapsForDifficulty("hard"))
                maps.Add(new RankMap { Id = map.id, Name = string.IsNullOrEmpty(map.name) ? map.id : map.name });
            if (string.IsNullOrEmpty(RankMapId) && maps.Count > 0) RankMapId = maps[0].Id;
            return maps;
        }

        public List<RankRow> RankRows()
        {
            List<RankRow> local = Rankings.Rows(repository.LoadLeaderboard(), RankMode, RankMapId, RankBoard);
            if (platform == null || !platform.RankOnline) return local;
            PublicBoardCache cache = FindCache(RankKey());
            if (cache == null || cache.fetchedAt <= 0) return local;
            return Rankings.Show(cache.rows, local, platform.AccountId, RankBoard);
        }

        public void NoteRankStatus()
        {
            if (platform == null || !platform.RankOnline || string.IsNullOrEmpty(RankMapId)) { RankStatus = "本机成绩"; return; }
            if (rankRequest) { RankStatus = "正在向 Steam 更新"; return; }
            PublicBoardCache cache = FindCache(RankKey());
            RankStatus = StatusText(cache == null ? 0 : cache.fetchedAt);
        }

        public void RefreshPublicRanks(Action changed)
        {
            if (platform == null || !platform.RankOnline || string.IsNullOrEmpty(RankMapId)) { RankStatus = "本机成绩"; return; }
            string key = RankKey();
            PublicBoardCache cache = FindCache(key);
            long fetched = cache == null ? 0 : cache.fetchedAt;
            long hold = cache == null ? 0 : cache.holdUntil;
            if (rankRequest) return;
            if (!Rankings.Due(fetched, hold, DateTime.UtcNow))
            {
                RankStatus = StatusText(fetched);
                return;
            }
            rankRequest = true;
            string board = RankBoard;
            RankStatus = "正在向 Steam 更新";
            changed?.Invoke();
            platform.DownloadRanks(Rankings.SteamName(RankMode, RankMapId, board), rows =>
            {
                rankRequest = false;
                PublicBoardCache saved = FindCache(key) ?? AddCache(key);
                if (rows == null)
                {
                    saved.holdUntil = DateTime.UtcNow.AddMinutes(5).Ticks;
                    TryPersist(() => repository.SavePublicBoards(Boards()));
                    RankStatus = StatusText(saved.fetchedAt);
                    if (RankKey() == key) changed?.Invoke();
                    return;
                }
                saved.fetchedAt = DateTime.UtcNow.Ticks;
                saved.holdUntil = 0;
                saved.rows = new List<RankRow>();
                foreach (PublicRank row in rows)
                {
                    int score = board == Rankings.Steps ? row.Secondary : row.Primary;
                    int steps = board == Rankings.Steps ? row.Primary : row.Secondary;
                    saved.rows.Add(new RankRow {
                        Rank = row.Rank, AccountId = row.AccountId, Name = row.Name, Score = score, Steps = steps
                    });
                }
                TryPersist(() => repository.SavePublicBoards(Boards()));
                RankStatus = StatusText(saved.fetchedAt);
                if (RankKey() == key) changed?.Invoke();
            });
        }

        public StepResult AdvanceReplay()
        {
            if (Mode != SessionMode.Replay || presenting || ReplayInvalid) return null;
            SelectedDamageStep = null;
            if (replayIndex == replay.commands.Count)
            {
                if (!StateAudit.Matches(state, replay.finalHash)) FailReplay("回放记录与对局结果不一致，无法继续播放。");
                Mode = SessionMode.ReplayFinished;
                replayPlaying = false;
                return null;
            }
            StepResult result = PlayReplayCommand(state, replayIndex);
            if (!result.Accepted)
            {
                FailReplay("回放记录有误，无法继续播放。"); return null;
            }
            replayIndex++; state = result.State.Copy(); presenting = true;
            return result;
        }

        public bool RewindReplay()
        {
            if (!CanOperateReplay || presenting || replayIndex <= 0) return false;
            SelectedDamageStep = null;
            Mode = SessionMode.Replay;
            replayIndex--;
            state = replay.initial.Copy();
            for (int i = 0; i < replayIndex; i++)
            {
                StepResult stepped = PlayReplayCommand(state, i);
                if (!stepped.Accepted)
                {
                    FailReplay("回放记录有误，无法继续播放。");
                    return false;
                }
                state = stepped.State.Copy();
            }
            presenting = false;
            return true;
        }

        private void PersistRun() => TryPersist(() => {
            repository.SaveRun(run.Copy());
            if (run.current.dead) SaveFinishedScore(run);
            if (!Rankings.IsRanked(run.current)) return;
            // 榜单内含完整回放，只在需要结算时读取。
            if (!run.current.dead)
            {
                if (run.current.steps != Rankings.Window || windowRecorded) return;
                LeaderboardFile window = repository.LoadLeaderboard();
                int windowRank = Rankings.SubmitWindow(window, run);
                if (windowRank > 0)
                {
                    repository.SaveLeaderboard(window);
                    RankNotes.Add("1000 步以内 第 " + windowRank + " 名");
                }
                windowRecorded = true;
                if (windowRank == 1) PublishBest(window, Rankings.WindowBoard);
                return;
            }
            LeaderboardFile board = repository.LoadLeaderboard();
            List<int> ranks = Rankings.SubmitDeath(board, run);
            if (ranks.Count > 0 && ranks[0] > 0) RankNotes.Add("分数最高 第 " + ranks[0] + " 名");
            if (ranks.Count > 1 && ranks[1] > 0) RankNotes.Add("生存步数 第 " + ranks[1] + " 名");
            if (ranks.Count > 2 && ranks[2] > 0)
                RankNotes.Add("1000 步以内 第 " + ranks[2] + " 名");
            windowRecorded = true;
            repository.SaveLeaderboard(board);
            if (ranks.Count > 0 && ranks[0] == 1) PublishBest(board, Rankings.Score);
            if (ranks.Count > 1 && ranks[1] == 1) PublishBest(board, Rankings.Steps);
            if (ranks.Count > 2 && ranks[2] == 1) PublishBest(board, Rankings.WindowBoard);
        });

        private void OfferAchievements()
        {
            if (platform == null || replay != null) return;
            platform.OfferAchievements(Achievements.Earned(state));
        }

        private void PublishBest(LeaderboardFile file, string boardKind)
        {
            if (platform == null || !platform.RankOnline || run?.current?.map == null) return;
            string mode = Rankings.ModeOf(run.current);
            List<RankRow> rows = Rankings.Rows(file, mode, run.current.map.id, boardKind);
            if (rows.Count == 0 || rows[0].RunId != run.runId) return;
            int primary = boardKind == Rankings.Steps ? rows[0].Steps : rows[0].Score;
            int secondary = boardKind == Rankings.Steps ? rows[0].Score : rows[0].Steps;
            platform.SubmitRank(Rankings.SteamName(mode, run.current.map.id, boardKind), primary, secondary);
        }

        private string RankKey() => RankMode + "/" + RankMapId + "/" + RankBoard;

        private PublicBoardFile Boards()
        {
            if (publicBoards != null) return publicBoards;
            publicBoards = new PublicBoardFile();
            TryPersist(() => publicBoards = repository.LoadPublicBoards());
            if (publicBoards == null) publicBoards = new PublicBoardFile();
            if (publicBoards.boards == null) publicBoards.boards = new List<PublicBoardCache>();
            return publicBoards;
        }

        private PublicBoardCache FindCache(string key)
        {
            foreach (PublicBoardCache board in Boards().boards)
                if (board != null && board.key == key) return board;
            return null;
        }

        private PublicBoardCache AddCache(string key)
        {
            var cache = new PublicBoardCache { key = key };
            Boards().boards.Add(cache);
            return cache;
        }

        private static string StatusText(long fetchedAt)
        {
            if (fetchedAt <= 0) return "本机成绩 · 暂无 Steam 榜缓存";
            DateTime local = new DateTime(fetchedAt, DateTimeKind.Utc).ToLocalTime();
            return "每 30 分钟从 Steam 更新，上次 " + local.ToString("HH:mm");
        }

        private void SaveFinishedScore(RunRecord completed)
        {
            PlayerProfile profile = repository.LoadProfile();
            if (!profile.scores.Exists(entry => entry.runId == completed.runId))
            {
                profile.Record(completed.runId, completed.current);
                repository.SaveProfile(profile);
            }
            BestScore = profile.BestScore;
        }

        private void TryPersist(Action action)
        {
            try { action(); }
            catch (Exception error) when (error is System.IO.InvalidDataException || error is System.IO.IOException || error is UnauthorizedAccessException ||
                error is ArgumentException || error is InvalidOperationException)
            { Notice = "保存失败，原文件已保留。" + error.Message; }
        }
    }
}
