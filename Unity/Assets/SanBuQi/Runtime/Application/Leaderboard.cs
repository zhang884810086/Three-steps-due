using System;
using System.Collections.Generic;

namespace SanBuQi.Application
{
    public sealed class RankEntry
    {
        public string runId;
        public string mapId;
        public string mapName;
        public string mode;
        public string board;
        public int score;
        public int steps;
        public long achievedAt;
        public RunRecord replay;
    }

    public sealed class LeaderboardFile
    {
        public int formatVersion = 1;
        public List<RankEntry> entries = new List<RankEntry>();
    }

    public sealed class RankMap
    {
        public string Id;
        public string Name;
    }

    public sealed class RankRow
    {
        public int Rank;
        public string RunId;
        public int Score;
        public int Steps;
        public bool Best;
        public bool CanWatch;
        public string Name;
        public string AccountId;
        public bool Self;
    }

    public sealed class PublicRank
    {
        public int Rank;
        public string AccountId;
        public string Name;
        public int Primary;
        public int Secondary;
    }

    public sealed class PublicBoardCache
    {
        public string key;
        public long fetchedAt;
        public long holdUntil;
        public List<RankRow> rows = new List<RankRow>();
    }

    public sealed class PublicBoardFile
    {
        public int formatVersion = 1;
        public List<PublicBoardCache> boards = new List<PublicBoardCache>();
    }

    // 困难和极限按地图分榜。标准局不进入。
    public static class Rankings
    {
        public const int Capacity = 100;
        public const int Window = 1000;
        public const string Score = "score";
        public const string Steps = "steps";
        public const string WindowBoard = "window";
        public static readonly long RefreshTicks = TimeSpan.FromMinutes(30).Ticks;

        // Steam 客户端会缓存下载结果，短于这个间隔再请求拿到的仍是旧榜。
        public static bool Due(long fetchedAtUtcTicks, long holdUntilUtcTicks, DateTime utcNow)
        {
            if (holdUntilUtcTicks > utcNow.Ticks) return false;
            if (fetchedAtUtcTicks <= 0) return true;
            return utcNow.Ticks - fetchedAtUtcTicks >= RefreshTicks;
        }

        public static string SteamName(string mode, string mapId, string board) =>
            "sbq_" + mode + "_" + mapId + "_" + board;

        public static bool IsRanked(SanBuQi.Core.GameState state) =>
            state?.map != null && state.map.difficulty == "hard" && !string.IsNullOrEmpty(state.map.id);

        public static string ModeOf(SanBuQi.Core.GameState state) =>
            state != null && state.rules != null && state.rules.initialHealth <= 1 ? "extreme" : "hard";

        public static int SubmitWindow(LeaderboardFile file, RunRecord run)
        {
            if (file == null || run?.current == null || !IsRanked(run.current) || run.current.dead) return 0;
            if (run.current.steps != Window) return 0;
            return Place(file, Entry(run, WindowBoard, run.current.score, Window), false);
        }

        public static List<int> SubmitDeath(LeaderboardFile file, RunRecord run)
        {
            var placed = new List<int>();
            if (file == null || run?.current == null || !IsRanked(run.current) || !run.current.dead) return placed;
            placed.Add(Place(file, Entry(run, Score, run.current.score, run.current.steps), false));
            placed.Add(Place(file, Entry(run, Steps, run.current.score, run.current.steps), false));
            if (run.current.steps <= Window)
                placed.Add(Place(file, Entry(run, WindowBoard, run.current.score, run.current.steps), false));
            return placed;
        }

        public static List<RankRow> Rows(LeaderboardFile file, string mode, string mapId, string board)
        {
            var rows = new List<RankRow>();
            if (file?.entries == null) return rows;
            var found = new List<RankEntry>();
            foreach (RankEntry entry in file.entries)
                if (entry != null && entry.mode == mode && entry.mapId == mapId && entry.board == board)
                    found.Add(entry);
            found.Sort((a, b) => Compare(a, b, board));
            for (int i = 0; i < found.Count; i++)
                rows.Add(new RankRow {
                    Rank = i + 1,
                    RunId = found[i].runId,
                    Score = found[i].score,
                    Steps = found[i].steps,
                    Best = i == 0,
                    CanWatch = found[i].replay != null
                });
            return rows;
        }

        public static List<RankRow> Show(IReadOnlyList<RankRow> published, IReadOnlyList<RankRow> local, string accountId, string board)
        {
            var shown = new List<RankRow>();
            if (published != null)
                foreach (RankRow row in published) shown.Add(CopyRow(row));
            RankRow mine = local != null && local.Count > 0 ? local[0] : null;
            if (mine != null && !string.IsNullOrEmpty(accountId))
            {
                int self = -1;
                for (int i = 0; i < shown.Count; i++)
                    if (shown[i].AccountId == accountId) { self = i; break; }
                bool better = self < 0 || Compare(EntryOf(mine), EntryOf(shown[self]), board) < 0;
                if (better)
                {
                    if (self >= 0) shown.RemoveAt(self);
                    var pending = new RankRow {
                        RunId = mine.RunId, Score = mine.Score, Steps = mine.Steps, CanWatch = mine.CanWatch,
                        AccountId = accountId, Name = "你（本机）", Self = true
                    };
                    // 同分同步数保留 Steam 的原始顺序，本机成绩放在已确认成绩之后。
                    int index = shown.FindIndex(row => Compare(EntryOf(pending), EntryOf(row), board) < 0);
                    shown.Insert(index < 0 ? shown.Count : index, pending);
                }
                else
                {
                    bool same = shown[self].Score == mine.Score && shown[self].Steps == mine.Steps;
                    shown[self].RunId = same ? mine.RunId : null;
                    shown[self].CanWatch = same && mine.CanWatch;
                    shown[self].Self = true;
                    if (string.IsNullOrEmpty(shown[self].Name)) shown[self].Name = "你";
                }
            }
            if (shown.Count > Capacity) shown.RemoveRange(Capacity, shown.Count - Capacity);
            for (int i = 0; i < shown.Count; i++)
            {
                shown[i].Rank = i + 1;
                shown[i].Best = false;
                shown[i].Self = !string.IsNullOrEmpty(accountId) && shown[i].AccountId == accountId;
            }
            return shown;
        }

        public static RunRecord Replay(LeaderboardFile file, string mode, string mapId, string board, string runId)
        {
            if (file?.entries == null) return null;
            foreach (RankEntry entry in file.entries)
                if (entry != null && entry.mode == mode && entry.mapId == mapId && entry.board == board && entry.runId == runId)
                    return entry.replay;
            return null;
        }

        private static int Place(LeaderboardFile file, RankEntry entry, bool replace)
        {
            if (file.entries == null) file.entries = new List<RankEntry>();
            for (int i = 0; i < file.entries.Count; i++)
            {
                RankEntry existing = file.entries[i];
                if (existing == null || existing.runId != entry.runId || existing.board != entry.board ||
                    existing.mode != entry.mode || existing.mapId != entry.mapId) continue;
                if (!replace) return 0;
                file.entries.RemoveAt(i);
                break;
            }
            file.entries.Add(entry);
            Trim(file, entry.mode, entry.mapId, entry.board);
            return RankOf(file, entry);
        }

        private static int RankOf(LeaderboardFile file, RankEntry entry)
        {
            var found = new List<RankEntry>();
            foreach (RankEntry item in file.entries)
                if (item != null && item.mode == entry.mode && item.mapId == entry.mapId && item.board == entry.board)
                    found.Add(item);
            found.Sort((a, b) => Compare(a, b, entry.board));
            for (int i = 0; i < found.Count; i++)
                if (found[i].runId == entry.runId) return i + 1;
            return 0;
        }

        private static void Trim(LeaderboardFile file, string mode, string mapId, string board)
        {
            var found = new List<RankEntry>();
            foreach (RankEntry item in file.entries)
                if (item != null && item.mode == mode && item.mapId == mapId && item.board == board)
                    found.Add(item);
            if (found.Count <= Capacity) return;
            found.Sort((a, b) => Compare(a, b, board));
            for (int i = Capacity; i < found.Count; i++) file.entries.Remove(found[i]);
        }

        private static int Compare(RankEntry a, RankEntry b, string board)
        {
            int primary = board == Steps ? b.steps.CompareTo(a.steps) : b.score.CompareTo(a.score);
            if (primary != 0) return primary;
            int secondary = board == Steps ? b.score.CompareTo(a.score) : a.steps.CompareTo(b.steps);
            if (secondary != 0) return secondary;
            return a.achievedAt.CompareTo(b.achievedAt);
        }

        private static RankEntry EntryOf(RankRow row) => new RankEntry { score = row.Score, steps = row.Steps };

        private static RankRow CopyRow(RankRow row) => new RankRow {
            Rank = row.Rank, RunId = row.RunId, Score = row.Score, Steps = row.Steps,
            Best = row.Best, CanWatch = row.CanWatch, Name = row.Name, AccountId = row.AccountId, Self = row.Self
        };

        private static RankEntry Entry(RunRecord run, string board, int score, int steps) => new RankEntry {
            runId = run.runId,
            mapId = run.current.map.id,
            mapName = run.current.map.name ?? "",
            mode = ModeOf(run.current),
            board = board,
            score = score,
            steps = steps,
            achievedAt = DateTime.UtcNow.Ticks,
            replay = run.Copy()
        };
    }
}
