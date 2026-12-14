using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SanBuQi.Application;

namespace SanBuQi.Infrastructure
{
    public sealed class WeeklyClient : IWeeklyRanks
    {
        static readonly HttpClient DefaultHttp = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        readonly HttpClient http;
        readonly string url,folder;
        readonly Func<Task<string>> ticket;
        readonly Func<string> name;
        Task flushing;
        bool queuedWhileSending;
        readonly System.Collections.Generic.Dictionary<string, long> latest = new System.Collections.Generic.Dictionary<string, long>();
        long sequence;
        readonly AtomicJsonStore cache;
        public WeeklyClient(string url,string folder,Func<Task<string>> ticket,Func<string> name, HttpClient transport = null) {
            http = transport ?? DefaultHttp;
            var uri=new Uri(url);
            if(uri.Scheme!="https" && !(uri.IsLoopback && uri.Scheme=="http")) throw new ArgumentException("周榜地址需要 HTTPS");
            this.url=url;this.folder=folder;this.ticket=ticket;this.name=name;
            Directory.CreateDirectory(folder);
            cache=new AtomicJsonStore(Path.Combine(folder,"boards"));
        }
        public async Task<WeeklyBoard> Request(string action,string mode,bool previous=false,RunRecord record=null) {
            string key = mode + (previous ? "-previous" : "-current") + ".json";
            long request = ++sequence;
            if (action == "board") latest[key] = request;
            var body=new {action,mode,previous,run=record?.weeklyToken,name=name(),moves=record==null?"":string.Concat(record.commands.Select(c=>(char)('0'+(int)c)))};
            using var req=new HttpRequestMessage(HttpMethod.Post,url);
            req.Content=new StringContent(JsonConvert.SerializeObject(body),Encoding.UTF8,"application/json");
            req.Headers.Add("X-Weekly-Ticket",await ticket());
            using var response=await http.SendAsync(req);
            string json=await response.Content.ReadAsStringAsync();
            if(!response.IsSuccessStatusCode) throw new IOException((string)JObject.Parse(json)["error"]??"连接失败");
            var data=JsonConvert.DeserializeObject<WeeklyBoard>(json);
            ValidateBoard(data);
            if (action == "board" && latest[key] == request)
            {
                data.fetched = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                // 公开结果已确认，缓存目录只读时仍允许查看。
                try { cache.Save(key, data, ValidateBoard); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
            return data;
        }
        static void ValidateBoard(WeeklyBoard board)
        {
            if (board == null || string.IsNullOrEmpty(board.map) || board.ends <= 0 ||
                board.rows == null || board.rows.Length > Rankings.Capacity || board.awards == null ||
                board.awards.Any(a => a == null) || board.rows.Any(r => r == null || r.Rank < 1 ||
                    r.Rank > Rankings.Capacity || r.Score < 0 || r.Steps < 0))
                throw new InvalidDataException("周榜数据不完整");
        }

        public WeeklyBoard Cached(string mode,bool previous) {
            string key=mode+(previous?"-previous":"-current")+".json";
            try {
                if(!cache.Exists(key))return null;
                var data=cache.Load<WeeklyBoard>(key,ValidateBoard);
                long target=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-(previous?604800:0);
                return target<data.ends && target>=data.ends-604800?data:null;
            } catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException) { return null; }
        }
        public bool Pending(string runId) => File.Exists(Path.Combine(folder,runId+".json"));
        public void Queue(RunRecord record) {
            string path=Path.Combine(folder,record.runId+".json");
            if(!File.Exists(path)) {
                File.WriteAllText(path+".tmp",JsonConvert.SerializeObject(record));
                File.Move(path+".tmp",path);
            }
            if (flushing != null && !flushing.IsCompleted) queuedWhileSending = true;
            else _ = Flush();
        }
        public Task Flush() => flushing!=null && !flushing.IsCompleted?flushing:(flushing=SendPending());
        async Task SendPending()
        {
            // 发送期间新结束的对局不在本轮文件列表中。只在有新记录时追加扫描，断网时不空转。
            do
            {
                queuedWhileSending = false;
                foreach (string path in Directory.GetFiles(folder, "*.json"))
                {
                    RunRecord record;
                    try
                    {
                        record = JsonConvert.DeserializeObject<RunRecord>(File.ReadAllText(path));
                        if (record == null || record.current == null || record.commands == null ||
                            string.IsNullOrEmpty(record.weeklyToken)) continue;
                    }
                    catch (Exception e) when (e is JsonException || e is IOException || e is UnauthorizedAccessException)
                    {
                        // 保留损坏的文件以便排查，继续处理同一目录的其他成绩。
                        continue;
                    }
                    try
                    {
                        if (record.weeklyEnds > DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                            await Request("finish", Rankings.ModeOf(record.current), false, record);
                        File.Delete(path);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
                    {
                        // 单局被拒绝不影响其他成绩。未确认的记录留到下次刷新。
                        continue;
                    }
                    catch (Exception) { return; } // 网络或账号不可用，等待下一次重试。
                }
            } while (queuedWhileSending);
        }
    }
}
