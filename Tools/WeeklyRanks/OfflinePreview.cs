#if SBQ_RANK_PREVIEW
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SanBuQi.Application;
using SanBuQi.Infrastructure;

// 只编入独立试玩副本。请求在进程内完成，无 Steam 凭证、监听端口或公开成绩。
partial class WeeklyServer
{
    public static IWeeklyRanks Preview(MapCatalog catalog, string folder)
    {
        Directory.CreateDirectory(folder);
        string service = Path.Combine(folder, "Service");
        Directory.CreateDirectory(service);
        file = Path.Combine(service, "ledger.json");
        maps = catalog.GetMapsForDifficulty("hard").ToArray();
        if (!File.Exists(file + ".key"))
        {
            byte[] bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            Save(file + ".key", Convert.ToBase64String(bytes));
        }
        secret = File.ReadAllText(file + ".key");
        return new WeeklyClient("https://preview.invalid/weekly", folder,
            () => Task.FromResult("preview"), () => "本机玩家", new HttpClient(new PreviewTransport()));
    }

    sealed class PreviewTransport : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var body = JObject.Parse(await request.Content.ReadAsStringAsync());
            return await Task.Run(() =>
            {
                lock (typeof(PreviewTransport))
                {
                    using var owner = new FileStream(file + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                    var state = File.Exists(file) ? JsonConvert.DeserializeObject<Store>(File.ReadAllText(file)) : new Store();
                    var page = Process(body, "preview", Week(), state, out bool dirty);
                    if (dirty) Save(file, JsonConvert.SerializeObject(state));
                    return new HttpResponseMessage(HttpStatusCode.OK) {
                        Content = new StringContent(JsonConvert.SerializeObject(page), Encoding.UTF8, "application/json")
                    };
                }
            }, token);
        }
    }
}
#endif
