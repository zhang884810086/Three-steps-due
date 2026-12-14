using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SanBuQi.Core;
using SanBuQi.Application;
using SanBuQi.Infrastructure;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Text;
using Newtonsoft.Json;

// 两种传输共用同一套客户端用例，测试账本和玩家目录均与正式数据隔离。
partial class WeeklyServer
{
    private sealed class StatusTracker : DelegatingHandler
    {
        public int UnavailableCount { get; private set; }
        public StatusTracker(HttpMessageHandler transport) : base(transport) { }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = await base.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.ServiceUnavailable) UnavailableCount++;
            return response;
        }
    }

    private sealed class TestTransport : HttpMessageHandler
    {
        readonly Func<int> currentWeek;
        public TestTransport(Func<int> currentWeek) => this.currentWeek = currentWeek;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string body = await request.Content.ReadAsStringAsync();
            var result = Dispatch(request.Headers.GetValues("X-Weekly-Ticket").Single(), () => body, currentWeek);
            return new HttpResponseMessage((HttpStatusCode)result.status) {
                Content = new StringContent(JsonConvert.SerializeObject(result.body), Encoding.UTF8, "application/json")
            };
        }
    }

    static async Task CheckClients(bool loopback = false)
    {
        local = true;
        secret = Convert.ToBase64String(new byte[32]);
        string root = Path.Combine(Path.GetDirectoryName(file), "check-" + Guid.NewGuid().ToString("N"));
        int week = Week();
        int ReadWeek() => Volatile.Read(ref week);
        using var server = loopback ? new HttpListener() : null;
        async Task Serve()
        {
            try
            {
                while (server.IsListening)
                    Handle(await server.GetContextAsync(), ReadWeek);
            }
            catch (Exception e) when (!server.IsListening && (e is HttpListenerException || e is ObjectDisposedException)) { }
        }
        Task serving = Task.CompletedTask;
        try
        {
            Directory.CreateDirectory(root);
            file = Path.Combine(root, "ledger.json");
            string origin = "http://127.0.0.1:8731/";
            HttpMessageHandler transport;
            if (loopback)
            {
                var probe = new TcpListener(IPAddress.Loopback, 0);
                probe.Start();
                int port = ((IPEndPoint)probe.LocalEndpoint).Port;
                probe.Stop();
                origin = $"http://127.0.0.1:{port}/";
                server.Prefixes.Add(origin);
                server.Start();
                serving = Serve();
                transport = new HttpClientHandler { UseProxy = false };
            }
            else transport = new TestTransport(ReadWeek);
            var tracker = new StatusTracker(transport);
            using var http = new HttpClient(tracker) { Timeout = TimeSpan.FromSeconds(8) };
            var clients = await ExerciseClients(http, new MapCatalog(maps, new Rules()), root, origin + "weekly");
            if (tracker.UnavailableCount != 4) throw new Exception("四次账本不可用请求应分别返回 503");
            Interlocked.Increment(ref week);
            int total = 0;
            foreach (var client in clients)
            {
                var current = await client.Request("board", "hard");
                var hard = await client.Request("board", "hard", true);
                var extreme = await client.Request("board", "extreme", true);
                int expected = WeeklyBoard.Reward(hard.personalRank) + WeeklyBoard.Reward(extreme.personalRank);
                if (current.week != week || current.rows.Length != 0 || current.participated ||
                    hard.week != week - 1 || extreme.week != week - 1 || hard.rows.Length != 2 || extreme.rows.Length != 2 ||
                    hard.personalRank == 0 || extreme.personalRank == 0 || current.balance != expected ||
                    hard.balance != expected || extreme.balance != expected || hard.awards.Sum(a => a.amount) != expected)
                    throw new Exception("HTTP 跨周账本或重复结算错误");
                total += expected;
            }
            if (total != 70 || JsonConvert.DeserializeObject<Store>(File.ReadAllText(file)).ledger.Count != 4)
                throw new Exception("HTTP 双榜发奖总额错误");
            Console.WriteLine((loopback ? "PASS loopback" : "PASS in-process") + ": two accounts, 503 retry after restart, rollover, 4 awards totaling 70, no duplicates");
        }
        finally
        {
            server?.Close();
            try { await serving; }
            finally { Directory.Delete(root, true); }
        }
    }

    static async Task<WeeklyClient[]> ExerciseClients(HttpClient http, MapCatalog catalog, string root, string url)
    {
        var clients = new WeeklyClient[2];
        for (int player = 1; player <= 2; player++)
        {
            string id = "local-" + Guid.NewGuid().ToString("N");
            string folder = Path.Combine(root, player.ToString());
            bool online = true;
            string nickname = "玩家" + player;
            WeeklyClient Connect() => new WeeklyClient(url, folder,
                () => online ? Task.FromResult(id) : throw new InvalidOperationException("offline"), () => nickname, http);
            var client = Connect();
            File.WriteAllText(Path.Combine(folder,"bad.json"), "{");
            foreach (string mode in new[] {"hard", "extreme"})
            {
                var session = new GameSession(catalog, new Rules(), new FileRepository(Path.Combine(folder, "game")), 1) { Weekly = client };
                for (int attempt = 0; attempt < 200; attempt++)
                {
                    var start = await client.Request("start", mode);
                    var state = GameEngine.CreateGame(session.WeeklyMap(start.map), (mode == "hard" ? GameRules.Hard : GameRules.Extreme).ToRules(), ulong.Parse(start.seed));
                    var commands = new System.Collections.Generic.List<GameCommand>();
                    var random = new Random(attempt);
                    while (!state.dead && commands.Count < 5000)
                    {
                        var options = GameEngine.GetAvailableActions(state);
                        var cmd = options[random.Next(options.Count)];
                        commands.Add(cmd);
                        state = GameEngine.Step(state, cmd).State;
                    }
                    if (!state.dead || state.score == 0) continue;
                    session.StartWeekly(start, mode);
                    online = false;
                    foreach (var command in commands)
                    {
                        session.Submit(command, true);
                        session.CompletePresentation();
                    }
                    string run = session.CurrentRunId;
                    await client.Flush();
                    if (!client.Pending(run)) throw new Exception("Pending score lost");
                    online = true;
                    // 暂时锁住测试账本，确认服务会拒绝写入。客户端重建后必须能从磁盘补交。
                    using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    {
                        await client.Flush();
                        if (!client.Pending(run)) throw new Exception("HTTP 503 丢失待传成绩");
                    }
                    session.Weekly = client = Connect();
                    await client.Flush();
                    var page = await client.Request("board", mode);
                    session.AttachWeeklyReplays(page, mode);
                    var me = page.rows.Single(r => r.Self);
                    if (client.Pending(run) || !me.CanWatch || me.Name != nickname || me.Score != state.score || client.Cached(mode, false) == null ||
                        page.rows.Length != player || page.rows.Any(r => !r.Self && !string.IsNullOrEmpty(r.RunId)))
                        throw new Exception($"pending={client.Pending(run)} watch={me.CanWatch} score={me.Score}/{state.score} cache={client.Cached(mode,false)!=null} rows={page.rows.Length}/{player} notice={session.Notice}");
                    session.WatchWeekly(me.RunId, page.map, mode);
                    while (session.IndexingDamage) session.IndexReplayDamage();
                    if (session.ReplayInvalid || session.ReplayLength != state.steps) throw new Exception("Replay mismatch");
                    Console.WriteLine($"PASS player {player} {mode}: offline queue, submit, board, cache, replay");
                    break;
                }
                if (!session.IsReplay) throw new Exception("No scoring run");
            }
            clients[player - 1] = client;
        }
        return clients;
    }
}
