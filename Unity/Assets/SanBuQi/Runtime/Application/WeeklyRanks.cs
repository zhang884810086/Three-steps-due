using System;
using System.Collections.Generic;
using System.Linq;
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
        public bool WeeklyTab = true, PreviousWeek;
        public string WeeklyMode = "hard";
        public string CurrentRunId => run?.runId;
        public long WeeklyEnd => run?.weeklyEnds ?? 0;
        public bool WeeklyGame => !string.IsNullOrEmpty(run?.weeklyToken);
        public MapDefinition WeeklyMap(string id) => catalog.GetMapsForDifficulty("hard").Find(m=>m.id==id);
        public void StartWeekly(WeeklyBoard data,string mode) {
            var map=WeeklyMap(data.map) ?? throw new InvalidOperationException("地图版本需要更新");
            Start(map,(mode=="hard"?GameRules.Hard:GameRules.Extreme).ToRules(),ulong.Parse(data.seed),data.run,data.ends);
        }
        public void WatchWeekly(string token,string map,string mode) {
            var entry=repository.LoadLeaderboard().entries.Find(e=>e.mapId==map && e.mode==mode && e.replay?.weeklyToken==token);
            if(entry==null) throw new InvalidOperationException("本机没有这局回放");
            BeginReplay(entry.replay.Copy(),ReplayOrigin.Leaderboard);
        }
        public bool HasWeeklyReplay(string token) => !string.IsNullOrEmpty(token) && repository.LoadLeaderboard().entries.Exists(e=>e.replay?.weeklyToken==token);
    }
}
