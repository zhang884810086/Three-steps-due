using System;
using System.Collections.Generic;
using SanBuQi.Core;

namespace SanBuQi.Application
{
    public enum SessionMode { Menu, Playing, Paused, Finished, Replay, ReplayFinished }

    [Serializable]
    public sealed class RunRecord
    {
        public int formatVersion = 1;
        public string runId;
        public GameState initial;
        public GameState current;
        public List<GameCommand> commands = new List<GameCommand>();
        public string finalHash;
        public string weeklyToken;
        public long weeklyEnds;
        public RunRecord Copy() => new RunRecord {
            weeklyToken = weeklyToken, weeklyEnds = weeklyEnds, formatVersion = formatVersion, runId = runId, initial = initial.Copy(), current = current.Copy(),
            commands = new List<GameCommand>(commands), finalHash = finalHash
        };
        public void Validate()
        {
            if (formatVersion != 1 || string.IsNullOrWhiteSpace(runId) || commands == null || initial == null || current == null)
                throw new System.IO.InvalidDataException("对局格式不兼容或数据不完整。");
            StateAudit.Validate(initial);
            StateAudit.Validate(current);
            if (initial.steps != 0 || initial.dead || current.steps != commands.Count)
                throw new System.IO.InvalidDataException("对局校验失败。");
            foreach (GameCommand command in commands)
                if (command < GameCommand.Up || command > GameCommand.Settle)
                    throw new System.IO.InvalidDataException("回放命令无效。");
            string fullHash = StateAudit.Fingerprint(current);
            if (fullHash == finalHash) return;
            // 旧摘要不含停留、第二排和光点年龄。只在命令能重放出同一份完整状态时接受，避免改坏这些字段仍能通过。
            if (StateAudit.FingerprintV1(current) == finalHash &&
                (ReplayMatchesCurrent(fullHash, false) || (MayUseLegacyLightSpawn && ReplayMatchesCurrent(fullHash, true)))) return;
            throw new System.IO.InvalidDataException("对局校验失败。");
        }

        internal bool MayUseLegacyLightSpawn => initial.rules.lightStay == 0 && initial.lights.Count > 0 &&
            (initial.lightAge == null || initial.lightAge.Count == 0);

        private bool ReplayMatchesCurrent(string fullHash, bool legacy)
        {
            GameState state = initial.Copy();
            foreach (GameCommand command in commands)
            {
                StepResult result = legacy
                    ? GameEngine.StepLegacyReplay(state, command)
                    : GameEngine.Step(state, command);
                if (!result.Accepted) return false;
                state = result.State;
            }
            // 早期标准局两端都没有年龄字段。重放时刷新光点会生成零值，只在比较副本中移除。
            if (MayUseLegacyLightSpawn && (current.lightAge == null || current.lightAge.Count == 0))
                state.lightAge.Clear();
            return StateAudit.Fingerprint(state) == fullHash;
        }
    }

    [Serializable]
    public sealed class ReplayLibrary
    {
        public int formatVersion = 1;
        public List<RunRecord> items = new List<RunRecord>();
    }

    public sealed class ReplayPick
    {
        public int Index;
        public string MapName;
        public int Score;
        public int Steps;
        public MapDefinition Map;
    }

    [Serializable]
    public sealed class ScoreEntry
    {
        public string runId;
        public string mapId;
        public string rulesVersion;
        public int score;
        public int steps;
    }

    [Serializable]
    public sealed class PlayerProfile
    {
        public int formatVersion = 1;
        public List<ScoreEntry> scores = new List<ScoreEntry>();
        public int BestScore
        {
            get { int best = 0; foreach (ScoreEntry score in scores) best = Math.Max(best, score.score); return best; }
        }
        public void Record(string id, GameState state)
        {
            if (scores.Exists(score => score.runId == id)) return;
            scores.Add(new ScoreEntry { runId = id, mapId = state.map.id, rulesVersion = state.rules.version,
                score = state.score, steps = state.steps });
            scores.Sort((a, b) => b.score.CompareTo(a.score));
            if (scores.Count > 100) scores.RemoveRange(100, scores.Count - 100);
        }
    }

    // 编号写入设置文件。展示顺序由外观页决定，不要重新排列旧编号。
    public enum PieceAppearance
    {
        Default = 0, Jade = 1, Chalcedony = 2, Amethyst = 3,
        Frost = 4, Phoenix = 5, MoonDragon = 6
    }

    [Serializable]
    public sealed class PlayerSettings
    {
        public const int MaxBoardZoom = 3;
        public int formatVersion = 1;
        public float volume = 0.5f;
        public float feedback = 0.5f;
        public bool fullscreen;
        public string uiTheme = "modern-flat";
        public bool useSprites = true;
        public PieceAppearance pieceAppearance = PieceAppearance.Default;
        public int boardZoom = 1;
        public string[] bindings = { "<Keyboard>/w", "<Keyboard>/s", "<Keyboard>/a", "<Keyboard>/d", "<Keyboard>/space" };
    }

    public interface IGameRepository
    {
        bool HasRun { get; }
        bool HasReplay { get; }
        string Notice { get; }
        void SaveRun(RunRecord record);
        RunRecord LoadRun();
        void SaveReplay(RunRecord record);
        void DeleteReplay(int index);
        RunRecord LoadReplay();
        IReadOnlyList<RunRecord> LoadReplays();
        LeaderboardFile LoadLeaderboard();
        void SaveLeaderboard(LeaderboardFile file);
        PublicBoardFile LoadPublicBoards();
        void SavePublicBoards(PublicBoardFile file);
        PlayerProfile LoadProfile();
        void SaveProfile(PlayerProfile profile);
    }

    public interface IPlatformServices : IDisposable
    {
        string AccountId { get; }
        bool OverlayActive { get; }
        bool RankOnline { get; }
        void Tick();
        // 只下载当前这一块榜的前 100 名。调用方自己守 30 分钟，这里不再轮询。
        void DownloadRanks(string steamName, Action<IReadOnlyList<PublicRank>> done);
        // 一局里的新最佳才上传。Steam 每个玩家每块榜只保留一个分数。
        void SubmitRank(string steamName, int score, int secondary);
        // 传入这一步已经达成的成就。平台自己去掉解锁过的，并控制上报频率。
        void OfferAchievements(IReadOnlyList<string> ids);
    }
}
