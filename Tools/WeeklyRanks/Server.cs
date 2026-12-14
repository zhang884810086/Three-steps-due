using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SanBuQi.Core;
using SanBuQi.Application;
using SanBuQi.Infrastructure;

partial class WeeklyServer
{
    public class Entry { public string account, name, mode, run; public int week, score, steps; public long order; }
    public class Store {
        public List<Entry> scores = new List<Entry>();
        public Dictionary<string,int> ledger = new Dictionary<string,int>();
        public Dictionary<string,int> submitted = new Dictionary<string,int>();
        public int settledThrough = -1;
        public long sequence;
    }
    static string file, secret;
#if !SBQ_RANK_PREVIEW
    static string apiKey, app;
    static bool local;
#endif
    static MapDefinition[] maps;
    // 北京时间 2024-01-01 04:00 起，每周一 04:00 切榜。
    const long Epoch = 1704052800L, WeekSeconds = 604800L;
    static int WeekAt(long unixSeconds) => (int)((unixSeconds - Epoch) / WeekSeconds);
    static int Week() => WeekAt(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    static string Mac(string data) {
        using var hash = new HMACSHA256(Convert.FromBase64String(secret));
        return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(data)));
    }
#if !SBQ_RANK_PREVIEW
    static string Account(string ticket) {
        if(local && ticket.StartsWith("local-") && Guid.TryParse(ticket.Substring(6),out _)) return ticket;
        if(local || ticket.Length>6000 || !System.Text.RegularExpressions.Regex.IsMatch(ticket,"^[A-Fa-f0-9]+$")) throw new ArgumentException("登录凭证无效");
        using var web = new WebClient();
        var result=JObject.Parse(web.DownloadString("https://partner.steam-api.com/ISteamUserAuth/AuthenticateUserTicket/v1/?identity=sbq-weekly&appid="+app+"&key="+Uri.EscapeDataString(apiKey)+"&ticket="+ticket))["response"]["params"];
        if ((string)result?["result"]!="OK") throw new ArgumentException("Steam 登录失败");
        return (string)result["steamid"];
    }
#endif
    static Entry[] Rows(Store s,int week,string mode) => s.scores.Where(x=>x.week==week && x.mode==mode).OrderByDescending(x=>x.score).ThenBy(x=>x.steps).ThenBy(x=>x.order).Take(100).ToArray();
    static object Process(JObject req,string account,int now,Store s,out bool changed) {
        string mode=(string)req["mode"], action=(string)req["action"];
        if(mode!="hard" && mode!="extreme") throw new ArgumentException("难度无效");
        changed=false;
        if(s.settledThrough<now-1) {
            foreach(int w in s.scores.Select(x=>x.week).Distinct().Where(x=>x>s.settledThrough && x<now))
                foreach(string m in new[]{"hard","extreme"}) {
                    int rank=0;
                    foreach(var e in Rows(s,w,m)) {
                        string key = e.account + "/" + w + "/" + m;
                        rank++;
                        if (!s.ledger.ContainsKey(key)) s.ledger.Add(key, WeeklyBoard.Reward(rank));
                    }
                }
            foreach(var expired in s.submitted.Where(p=>p.Value<now).Select(p=>p.Key).ToArray()) s.submitted.Remove(expired);
            s.settledThrough=now-1; changed=true;
        }
        int week=now-(action=="board" && (bool?)req["previous"]==true?1:0);
        var map=maps[week%maps.Length];
        string token="", seed="";
        if(action=="start") {
            byte[] bytes=new byte[8]; using(var rng=RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            seed=BitConverter.ToUInt64(bytes,0).ToString();
            token=seed+"."+Mac(account+"/"+week+"/"+mode+"/"+map.id+"/"+seed);
        } else if(action=="finish") {
            string run=(string)req["run"]??"";
            var parts=run.Split('.');
            if(parts.Length!=2 || parts[1]!=Mac(account+"/"+week+"/"+mode+"/"+map.id+"/"+parts[0])) throw new ArgumentException("周次已结束或对局无效");
            if(!s.submitted.ContainsKey(run)) {
            var state=GameEngine.CreateGame(map,(mode=="hard"?GameRules.Hard:GameRules.Extreme).ToRules(),ulong.Parse(parts[0]));
            foreach(char c in (string)req["moves"]) {
                if(c<'0'||c>'4'||state.dead) throw new ArgumentException("记录无效");
                var step=GameEngine.Step(state,(GameCommand)(c-'0'));
                if(!step.Accepted) throw new ArgumentException("记录无效");
                state=step.State;
            }
            if(!state.dead) throw new ArgumentException("对局尚未结束");
            var old=s.scores.Find(x=>x.account==account && x.week==week && x.mode==mode);
            if(state.score>0 && (old==null || state.score>old.score || state.score==old.score && state.steps<old.steps)) {
                if(old!=null) s.scores.Remove(old);
                string name=(string)req["name"]??"玩家";
                s.scores.Add(new Entry{account=account,name=name.Substring(0,Math.Min(name.Length,48)),week=week,mode=mode,score=state.score,steps=state.steps,run=run,order=++s.sequence}); changed=true;
            }
            s.submitted[run]=week;changed=true;
            }
        } else if(action!="board") throw new ArgumentException("请求无效");
        var rows=Rows(s,week,mode).Select((e,i)=>new {Rank=i+1,Name=e.name,Score=e.score,Steps=e.steps,Self=e.account==account,RunId=e.account==account?e.run:""}).ToArray();
        string prefix=account+"/"+(now-1)+"/";
        return new { week,map=map.id,ends=Epoch + (week + 1) * WeekSeconds,run=token,seed,rows,
            personalScore=s.scores.Find(e=>e.week==week && e.mode==mode && e.account==account)?.score??0, personalRank=Array.FindIndex(rows,r=>r.Self)+1,
            participated=s.scores.Any(e=>e.week==week && e.mode==mode && e.account==account),
            awards=new[]{"hard","extreme"}.Select(m=>new {mode=m,rank=Array.FindIndex(Rows(s,now-1,m),e=>e.account==account)+1,amount=s.ledger.TryGetValue(prefix+m,out int n)?n:0}),
            balance=s.ledger.Where(p=>p.Key.StartsWith(account+"/",StringComparison.Ordinal)).Sum(p=>p.Value)};
    }
    static void Save(string path,string content) {
        File.WriteAllText(path+".tmp",content);
        if(File.Exists(path)) File.Replace(path+".tmp",path,null); else File.Move(path+".tmp",path);
    }
#if !SBQ_RANK_PREVIEW
    static void Main(string[] args) {
        // One service instance owns the ledger. Crash recovery uses atomic replacement.
        file=Path.GetFullPath(args[1]); Directory.CreateDirectory(Path.GetDirectoryName(file));
        using var owner=new FileStream(file+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        var catalog=ContentLoader.Load(args[0],out _); maps=catalog.GetMapsForDifficulty("hard").ToArray();
        if(args.Contains("--test") || args.Contains("--test-http")) {
            if(args.Contains("--test")) SelfTest();
            if(args.Contains("--test-http")) CheckClients(true).GetAwaiter().GetResult();
            return;
        }
        local=args.Contains("--local"); apiKey=Environment.GetEnvironmentVariable("STEAM_WEB_KEY"); app=Environment.GetEnvironmentVariable("STEAM_APP_ID");
        if(!local && (string.IsNullOrEmpty(apiKey)||string.IsNullOrEmpty(app))) throw new ArgumentException("缺少 Steam 服务凭证");
        if(!File.Exists(file+".key")) {byte[] bytes=new byte[32];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);Save(file+".key",Convert.ToBase64String(bytes));}
        secret=File.ReadAllText(file+".key");
        using var server=new HttpListener();server.Prefixes.Add("http://127.0.0.1:8731/");server.Start();
        while(true) Handle(server.GetContext(), Week);
    }
    static void Handle(HttpListenerContext ctx, Func<int> currentWeek)
    {
        var request = ctx.Request;
        if (request.HttpMethod != "POST" || request.Url.AbsolutePath != "/weekly" ||
            request.ContentLength64 < 1 || request.ContentLength64 > 1048576)
        {
            Reply(ctx, 400, new { error = "请求无效" });
            return;
        }
        var result = Dispatch(request.Headers["X-Weekly-Ticket"] ?? "", () =>
        {
            using var input = new StreamReader(request.InputStream);
            return input.ReadToEnd();
        }, currentWeek);
        Reply(ctx, result.status, result.body);
    }

    static (int status, object body) Dispatch(string ticket, Func<string> readBody, Func<int> currentWeek)
    {
        try
        {
            string account = Account(ticket);
            var body = JObject.Parse(readBody());
            var state = File.Exists(file) ? JsonConvert.DeserializeObject<Store>(File.ReadAllText(file)) : new Store();
            var response = Process(body, account, currentWeek(), state, out bool dirty);
            if (dirty) Save(file, JsonConvert.SerializeObject(state));
            return (200, response);
        }
        catch (ArgumentException e) { return (400, new { error = e.Message }); }
        catch (Exception) { return (503, new { error = "周榜服务暂时不可用" }); }
    }
    static void SelfTest() {
        secret=Convert.ToBase64String(new byte[32]);
        var store=new Store();
        int w=Week();
        foreach(var mode in new[]{"hard","extreme"}) {
            var start=new JObject {["action"]="start",["mode"]=mode};
            // Randomly generated starts are retried until the test has a scoring run.
            bool scored=false;
            for(int attempt=0;attempt<150 && !scored;attempt++) {
                var data=JObject.FromObject(Process(start,"alice",w,store,out _));
                var state=GameEngine.CreateGame(maps[w%maps.Length],(mode=="hard"?GameRules.Hard:GameRules.Extreme).ToRules(),ulong.Parse((string)data["seed"]));
                var moves=new StringBuilder();var random=new Random(attempt);
                while(!state.dead && moves.Length<5000) {
                    var legal=GameEngine.GetAvailableActions(state);
                    var cmd=legal[random.Next(legal.Count)];
                    moves.Append((char)('0'+(int)cmd));state=GameEngine.Step(state,cmd).State;
                }
                if(!state.dead || state.score<1) continue;
                var finish=new JObject {["mode"]=mode,["action"]="finish",["run"]=data["run"],["moves"]=moves.ToString()};
                Process(finish,"alice",w,store,out _);Process(finish,"alice",w,store,out _);scored=true;
            }
            if(!scored) throw new Exception("无法生成有效测试成绩");
        }
        store.scores.Add(new Entry{account="bob",week=w,mode="extreme",score=int.MaxValue});
        var previous=new JObject {["action"]="board",["previous"]=true,["mode"]="hard"};
        for(int i=0;i<2;i++){
            var page=JObject.FromObject(Process(previous,"alice",w+1,store,out _));
            if((int)page["balance"]!=35 || (int)page["awards"][0]["amount"]!=20 || (int)page["awards"][1]["amount"]!=15) throw new Exception("双榜结算错误");
            store=JsonConvert.DeserializeObject<Store>(JsonConvert.SerializeObject(store));
        }
        CheckSettlement(w);
        CheckClients().GetAwaiter().GetResult();
        Console.WriteLine("PASS: replay, duplicate submission, cutoff, tie order, top 100, both rewards, offline catch-up and reload");
    }

    static void CheckSettlement(int w)
    {
        long cutoff = new DateTimeOffset(2026, 12, 14, 4, 0, 0, TimeSpan.FromHours(8)).ToUnixTimeSeconds();
        if (WeekAt(cutoff - 1) + 1 != WeekAt(cutoff)) throw new Exception("周界不在周一 04:00");
        var s = new Store();
        for (int i = 1; i <= 101; i++)
            s.scores.Add(new Entry { account = "p" + i, week = w, mode = "hard", score = 42, steps = 20, order = i });
        s.scores.Add(new Entry { account = "p4", week = w, mode = "extreme", score = 21, steps = 8, order = 2 });
        s.scores.Add(new Entry { account = "p2", week = w, mode = "extreme", score = 21, steps = 7, order = 3 });
        s.scores.Add(new Entry { account = "p4", week = w - 1, mode = "extreme", score = 50, steps = 10 });
        var request = new JObject { ["action"]="board", ["mode"]="hard", ["previous"]=true };
        // 在跨周补发前已有一笔记录，不能重复入账。
        s.ledger["p4/" + w + "/hard"] = 10;
        var page = JObject.FromObject(Process(request, "p4", w + 1, s, out _));
        if ((int)page["balance"] != 45 || (int)page["personalRank"] != 4 ||
            (int)page["awards"][1]["rank"] != 2 || s.ledger.Count != 103)
            throw new Exception("同分排序或离线补发失败");
        foreach (int rank in new[] { 1, 2, 3, 4, 10, 11, 100, 101 })
        {
            int expected = rank == 1 ? 20 : rank <= 3 ? 15 : rank <= 10 ? 10 : rank <= 100 ? 5 : 0;
            s.ledger.TryGetValue("p" + rank + "/" + w + "/hard", out int amount);
            if (amount != expected) throw new Exception("奖励边界错误 " + rank);
        }
        var outside = JObject.FromObject(Process(request, "p101", w + 1, s, out bool changed));
        if (changed || (int)outside["personalRank"] != 0 || !(bool)outside["participated"] ||
            (int)outside["balance"] != 0 || outside["rows"].Count() != 100)
            throw new Exception("榜外成绩或重复结算错误");
    }
    static void Reply(HttpListenerContext ctx,int status,object value) {
        try {var data=Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(value));ctx.Response.StatusCode=status;ctx.Response.ContentLength64=data.Length;ctx.Response.OutputStream.Write(data,0,data.Length);ctx.Response.Close();} catch(IOException){} catch(HttpListenerException){}
    }
#endif
}
