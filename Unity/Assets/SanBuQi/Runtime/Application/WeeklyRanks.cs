using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SanBuQi.Core;

namespace SanBuQi.Application
{
    public class WeeklyAward { public string mode; public int rank, amount; }
    public class WeeklyBoard {
        public int week, balance;
        public long ends;
        public string map, run, seed;
        public bool participated;
        public int personalScore, personalRank;
        public long fetched;
        public RankRow[] rows = Array.Empty<RankRow>();
        public WeeklyAward[] awards = Array.Empty<WeeklyAward>();

        public static int Reward(int rank) => rank < 1 || rank > 100 ? 0 :
            rank == 1 ? 20 : rank <= 3 ? 15 : rank <= 10 ? 10 : 5;

        public string Summary(bool previous)
        {
            if (previous)
            {
                int total = 0;
                string Result(string mode)
                {
                    WeeklyAward award = Array.Find(awards, item => item.mode == mode);
                    if (award == null) return "待确认";
                    if (award.rank <= 0) return "未入围";
                    total += award.amount;
                    return $"第 {award.rank} 名 · " + (award.amount > 0 ? $"已到账 {award.amount}" : "待到账");
                }
                string hard = Result("hard"), extreme = Result("extreme");
                return $"困难  {hard}     极限  {extreme}\n上周合计 {total} 棋印";
            }
            RankRow self = Array.Find(rows, row => row.Self);
            if (self == null) return participated ? $"当周最佳 {personalScore} 分   ·   暂未进入前 100" : "本周还没有成绩";
            string summary = $"你  第 {self.Rank} 名   ·   {self.Score} 分   ·   当前奖励档 {Reward(self.Rank)} 棋印";
            if (self.Rank == 1) return summary;
            int target = self.Rank <= 3 ? 1 : self.Rank <= 10 ? 3 : 10;
            RankRow ahead = Array.Find(rows, row => row.Rank == target);
            if (ahead == null) return summary;
            int gap = ahead.Score - self.Score;
            return summary + $"\n第 {target} 名  {ahead.Score} 分   ·   " +
                (gap > 0 ? $"相差 {gap} 分" : $"同分，需少于 {ahead.Steps} 步");
        }
    }
    public interface IWeeklyRanks {
        Task<WeeklyBoard> Request(string action,string mode,bool previous=false,RunRecord record=null);
        WeeklyBoard Cached(string mode,bool previous);
        bool Pending(string runId);
        void Queue(RunRecord record);
        Task Flush();
    }
    public partial class GameSession
    {
        public IWeeklyRanks Weekly { get; set; }
        public string RankFocus;
        public float RankScroll=1;
        public bool WeeklyTab = true, PreviousWeek, FocusWeeklySelf;
        public string CurrentWeekMode = "hard";
        public string WeeklyMode = "hard";
        public string CurrentRunId => run?.runId;
        public long WeeklyEnd => run?.weeklyEnds ?? 0;
        public bool WeeklyGame => !string.IsNullOrEmpty(run?.weeklyToken);
        public MapDefinition WeeklyMap(string id) => catalog.GetMapsForDifficulty("hard").Find(m=>m.id==id);
        public void StartWeekly(WeeklyBoard data,string mode) {
            var map=WeeklyMap(data.map) ?? throw new InvalidOperationException("地图版本需要更新");
            if ((mode != "hard" && mode != "extreme") || string.IsNullOrEmpty(data.run) ||
                !ulong.TryParse(data.seed, out ulong seed) || data.ends <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                throw new InvalidOperationException("本周挑战已更新，请刷新榜单。");
            WeeklyMode = mode;
            PreviousWeek = false;
            Start(map,(mode=="hard"?GameRules.Hard:GameRules.Extreme).ToRules(),seed,data.run,data.ends);
        }
        public void WatchWeekly(string token,string map,string mode) {
            var entry=repository.LoadLeaderboard().entries.Find(e=>e.mapId==map && e.mode==mode && e.replay?.weeklyToken==token && e.replay.current.dead);
            if(entry==null) throw new InvalidOperationException("本机没有这局回放");
            BeginReplay(entry.replay.Copy(),ReplayOrigin.Leaderboard);
        }
        public void AttachWeeklyReplays(WeeklyBoard board, string mode)
        {
            // 1000 步窗口榜可能保留同一局的中途快照，周榜只播放完整对局。
            LeaderboardFile local = null;
            foreach (RankRow row in board.rows)
            {
                row.CanWatch = false;
                if (!row.Self || string.IsNullOrEmpty(row.RunId)) continue;
                local ??= repository.LoadLeaderboard();
                row.CanWatch = local.entries.Exists(entry => entry.mapId == board.map && entry.mode == mode &&
                    entry.replay?.weeklyToken == row.RunId && entry.replay.current.dead);
            }
        }
    }
}
