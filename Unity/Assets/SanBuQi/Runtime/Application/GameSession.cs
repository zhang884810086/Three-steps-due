using System;
using SanBuQi.Core;

namespace SanBuQi.Application
{
    public sealed class GameSession
    {
        private readonly MapCatalog catalog;
        private readonly Rules rules;
        private readonly IGameRepository repository;
        private Pcg32 mapRandom;
        private Pcg32 seedRandom;
        private RunRecord run;
        private RunRecord replay;
        private GameState state;
        private bool presenting;
        private int replayIndex;
        private SessionMode resumeMode;
        public SessionMode Mode { get; private set; } = SessionMode.Menu;
        public string Notice { get; private set; } = "";
        public GameState Snapshot => state?.Copy();
        public Rules Rules => state != null && Mode != SessionMode.Menu ? state.rules.Copy() : rules.Copy();
        public bool HasRun { get; private set; }
        public bool HasReplay => repository.HasReplay;
        public bool IsReplay => replay != null;
        public int BestScore { get; private set; }
        public bool CanAcceptInput => Mode == SessionMode.Playing && !presenting;

        public GameSession(MapCatalog catalog, Rules rules, IGameRepository repository, ulong seed)
        {
            this.catalog = catalog; this.rules = rules.Copy(); this.repository = repository;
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
            MapDefinition map = catalog.SelectForDifficulty(ref mapRandom, difficulty);
            ulong seed = ((ulong)seedRandom.Next() << 32) | seedRandom.Next();
            Rules selected = difficulty == "hard" ? GameRules.Hard.ToRules() : rules;
            Start(map, selected, seed);
        }

        public void StartDeveloperGame(MapDefinition map, ulong seed) => Start(map, rules, seed);

        private void Start(MapDefinition map, Rules selected, ulong seed)
        {
            state = GameEngine.CreateGame(map, selected, seed);
            run = new RunRecord { runId = Guid.NewGuid().ToString("N"), initial = state.Copy(),
                current = state.Copy(), finalHash = StateAudit.Fingerprint(state) };
            replay = null; presenting = false; Notice = ""; Mode = SessionMode.Playing; HasRun = true;
            PersistRun();
        }

        public void ContinueGame()
        {
            RunRecord loaded = repository.LoadRun();
            loaded.Validate();
            if (loaded.current.dead) throw new InvalidOperationException("上一局已经结束了，请开一局新的。");
            run = loaded.Copy(); state = loaded.current.Copy(); replay = null; presenting = false;
            Notice = repository.Notice; Mode = SessionMode.Playing;
        }

        public StepResult Submit(GameCommand command)
        {
            if (!CanAcceptInput) return null;
            StepResult result = GameEngine.Step(state, command);
            if (!result.Accepted) { Notice = result.Reason; return result; }
            Notice = "";
            state = result.State.Copy();
            run.commands.Add(command);
            run.current = state.Copy(); run.finalHash = StateAudit.Fingerprint(state);
            presenting = true;
            PersistRun();
            if (state.dead)
            {
                Mode = SessionMode.Finished;
                HasRun = false;
            }
            return result;
        }

        public void CompletePresentation() => presenting = false;

        public void Pause()
        {
            if (Mode != SessionMode.Playing && Mode != SessionMode.Replay) return;
            resumeMode = Mode; Mode = SessionMode.Paused;
        }

        public void Resume() { if (Mode == SessionMode.Paused) Mode = resumeMode; }

        public void ReturnToMenu()
        {
            if (run != null && replay == null) PersistRun();
            Mode = SessionMode.Menu; presenting = false;
        }

        // 回放时没有可保存的对局。返回值说明这次有没有真的写进回放槽。
        public bool SaveReplay()
        {
            if (run == null || replay != null) return false;
            Notice = "";
            TryPersist(() => repository.SaveReplay(run.Copy()));
            return Notice.Length == 0;
        }

        public void StartReplay()
        {
            RunRecord loaded = repository.LoadReplay();
            loaded.Validate();
            replay = loaded.Copy(); state = replay.initial.Copy(); replayIndex = 0;
            presenting = false; Notice = repository.Notice; Mode = SessionMode.Replay;
        }

        public StepResult AdvanceReplay()
        {
            if (Mode != SessionMode.Replay || presenting) return null;
            if (replayIndex == replay.commands.Count)
            {
                if (StateAudit.Fingerprint(state) != replay.finalHash) Notice = "回放记录与对局结果不一致，无法继续播放。";
                Mode = SessionMode.ReplayFinished;
                return null;
            }
            StepResult result = GameEngine.Step(state, replay.commands[replayIndex]);
            if (!result.Accepted)
            {
                Notice = "回放记录有误，无法继续播放。"; Mode = SessionMode.ReplayFinished; return null;
            }
            replayIndex++; state = result.State.Copy(); presenting = true;
            return result;
        }

        private void PersistRun() => TryPersist(() => {
            repository.SaveRun(run.Copy());
            if (run.current.dead) SaveFinishedScore(run);
        });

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
