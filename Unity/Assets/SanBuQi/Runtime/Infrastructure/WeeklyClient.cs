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
        static readonly HttpClient http = new HttpClient { Timeout=TimeSpan.FromSeconds(20) };
        readonly string url,folder;
        readonly Func<Task<string>> ticket;
        readonly Func<string> name;
        Task flushing;
        readonly AtomicJsonStore cache;
        public WeeklyClient(string url,string folder,Func<Task<string>> ticket,Func<string> name) {
            var uri=new Uri(url);
            if(uri.Scheme!="https" && !(uri.IsLoopback && uri.Scheme=="http")) throw new ArgumentException("周榜地址需要 HTTPS");
            this.url=url;this.folder=folder;this.ticket=ticket;this.name=name;
            Directory.CreateDirectory(folder);
            cache=new AtomicJsonStore(Path.Combine(folder,"boards"));
        }
        public async Task<WeeklyBoard> Request(string action,string mode,bool previous=false,RunRecord record=null) {
            var body=new {action,mode,previous,run=record?.weeklyToken,name=name(),moves=record==null?"":string.Concat(record.commands.Select(c=>(char)('0'+(int)c)))};
            using var req=new HttpRequestMessage(HttpMethod.Post,url);
            req.Content=new StringContent(JsonConvert.SerializeObject(body),Encoding.UTF8,"application/json");
            req.Headers.Add("X-Weekly-Ticket",await ticket());
            using var response=await http.SendAsync(req);
            string json=await response.Content.ReadAsStringAsync();
            if(!response.IsSuccessStatusCode) throw new IOException((string)JObject.Parse(json)["error"]??"连接失败");
            var data=JsonConvert.DeserializeObject<WeeklyBoard>(json);
            if(action=="board") {
                data.fetched=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                cache.Save(mode+(previous?"-previous":"-current")+".json",data,_=>{});
            }
            return data;
        }
        public WeeklyBoard Cached(string mode,bool previous) {
            string key=mode+(previous?"-previous":"-current")+".json";
            try {
                if(!cache.Exists(key))return null;
                var data=cache.Load<WeeklyBoard>(key,_=>{});
                long target=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-(previous?604800:0);
                return target<data.ends && target>=data.ends-604800?data:null;
            } catch(IOException){return null;}
        }
        public bool Pending(string runId) => File.Exists(Path.Combine(folder,runId+".json"));
        public void Queue(RunRecord record) {
            string path=Path.Combine(folder,record.runId+".json");
            if(!File.Exists(path)) {
                File.WriteAllText(path+".tmp",JsonConvert.SerializeObject(record));
                File.Move(path+".tmp",path);
            }
            _=Flush();
        }
        public Task Flush() => flushing!=null && !flushing.IsCompleted?flushing:(flushing=SendPending());
        async Task SendPending() {
            foreach(string path in Directory.GetFiles(folder,"*.json")) {
                try {
                    var record=JsonConvert.DeserializeObject<RunRecord>(File.ReadAllText(path));
                    if(record.weeklyEnds>DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                        await Request("finish",Rankings.ModeOf(record.current),false,record);
                    File.Delete(path);
                } catch(Exception){return;}
            }
        }
    }
}
