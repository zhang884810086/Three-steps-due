using System;
using System.Collections.Generic;
using SanBuQi.Application;
using Steamworks;

namespace SanBuQi.Platform
{
    public sealed class SteamPlatform : IPlatformServices
    {
        private enum JobKind { Download, Submit }

        private sealed class Job
        {
            public JobKind Kind;
            public string Name;
            public int Score;
            public int Secondary;
            public Action<IReadOnlyList<PublicRank>> Done;
        }

        private readonly Callback<GameOverlayActivated_t> overlay;
        private readonly CallResult<LeaderboardFindResult_t> findCall;
        private readonly CallResult<LeaderboardScoresDownloaded_t> downloadCall;
        private readonly CallResult<LeaderboardScoreUploaded_t> uploadCall;
        private readonly Dictionary<string, SteamLeaderboard_t> handles = new Dictionary<string, SteamLeaderboard_t>();
        private readonly Queue<Job> jobs = new Queue<Job>();
        private readonly HashSet<string> unlocked = new HashSet<string>();
        private Job current;
        private bool busy;
        private bool initialized;
        private Callback<GetTicketForWebApiResponse_t> ticketCallback;
        private HAuthTicket webHandle;
        private System.Threading.Tasks.TaskCompletionSource<string> webTicket;
        public string DisplayName => SteamFriends.GetPersonaName();
        public System.Threading.Tasks.Task<string> WeeklyTicket() {
            if(webTicket != null && !webTicket.Task.IsFaulted) return webTicket.Task;
            webTicket = new System.Threading.Tasks.TaskCompletionSource<string>();
            if(ticketCallback==null) ticketCallback=Callback<GetTicketForWebApiResponse_t>.Create(r=>{
                if(r.m_hAuthTicket!=webHandle) return;
                if(r.m_eResult==EResult.k_EResultOK) webTicket.TrySetResult(BitConverter.ToString(r.m_rgubTicket,0,r.m_cubTicket).Replace("-",""));
                else webTicket.TrySetException(new InvalidOperationException("Steam 登录失败"));
            });
            webHandle=SteamUser.GetAuthTicketForWebApi("sbq-weekly");
            if(webHandle==HAuthTicket.Invalid) webTicket.TrySetException(new InvalidOperationException("Steam 登录失败"));
            return webTicket.Task;
        }
        private bool statsDirty;
        private long nextStore;

        public string AccountId { get; private set; }
        public bool OverlayActive { get; private set; }
        public bool RankOnline => initialized;

        public SteamPlatform(uint appId)
        {
            if (appId == 0) throw new ArgumentException("Steam 构建需要正式 App ID。");
            if (SteamAPI.RestartAppIfNecessary(new AppId_t(appId)))
                throw new InvalidOperationException("Steam 正在重新启动游戏，请从 Steam 库启动。");
            if (!SteamAPI.Init()) throw new InvalidOperationException("Steam 初始化失败，请检查客户端与游戏所有权。");
            initialized = true;
            AccountId = SteamUser.GetSteamID().m_SteamID.ToString(System.Globalization.CultureInfo.InvariantCulture);
            overlay = Callback<GameOverlayActivated_t>.Create(value => OverlayActive = value.m_bActive != 0);
            findCall = CallResult<LeaderboardFindResult_t>.Create(OnFound);
            downloadCall = CallResult<LeaderboardScoresDownloaded_t>.Create(OnDownloaded);
            uploadCall = CallResult<LeaderboardScoreUploaded_t>.Create(OnUploaded);
        }

        public void Tick()
        {
            if (!initialized) return;
            SteamAPI.RunCallbacks();
            TryStore(false);
        }

        // SetAchievement 只写在本机。StoreStats 才通知 Steam，弹窗也发生在这一次。
        // 太频繁会被拒绝，所以成功之后至少隔 10 分钟再写。退出时再尝试一次。
        public void OfferAchievements(IReadOnlyList<string> ids)
        {
            if (!initialized || ids == null) return;
            foreach (string id in ids)
            {
                if (string.IsNullOrEmpty(id) || unlocked.Contains(id)) continue;
                if (!SteamUserStats.GetAchievement(id, out bool achieved)) continue;
                if (!achieved && !SteamUserStats.SetAchievement(id)) continue;
                unlocked.Add(id);
                if (!achieved) statsDirty = true;
            }
            TryStore(false);
        }

        private void TryStore(bool exiting)
        {
            if (!initialized || !statsDirty) return;
            long now = DateTime.UtcNow.Ticks;
            if (!exiting && now < nextStore) return;
            if (SteamUserStats.StoreStats())
            {
                statsDirty = false;
                nextStore = now + TimeSpan.FromMinutes(10).Ticks;
            }
            else nextStore = now + TimeSpan.FromMinutes(1).Ticks;
        }

        // 下载只取当前榜的前 100 名。分数是一个 int32，附带的整数最多 64 个，这里只放另一项成绩。
        // 回放不放进榜的详情，也不在刷新时重写 Steam 云文件。上传只用 KeepBest，而且只在新最佳时调用。
        public void DownloadRanks(string steamName, Action<IReadOnlyList<PublicRank>> done)
        {
            if (!initialized || string.IsNullOrEmpty(steamName)) { done?.Invoke(null); return; }
            jobs.Enqueue(new Job { Kind = JobKind.Download, Name = steamName, Done = done });
            Pump();
        }

        public void SubmitRank(string steamName, int score, int secondary)
        {
            if (!initialized || string.IsNullOrEmpty(steamName) || score < 0) return;
            jobs.Enqueue(new Job { Kind = JobKind.Submit, Name = steamName, Score = score, Secondary = secondary });
            Pump();
        }

        private void Pump()
        {
            if (busy || jobs.Count == 0 || !initialized) return;
            current = jobs.Dequeue();
            busy = true;
            if (handles.TryGetValue(current.Name, out SteamLeaderboard_t handle) && handle.m_SteamLeaderboard != 0)
                Begin(handle);
            else
                findCall.Set(SteamUserStats.FindOrCreateLeaderboard(current.Name,
                    ELeaderboardSortMethod.k_ELeaderboardSortMethodDescending,
                    ELeaderboardDisplayType.k_ELeaderboardDisplayTypeNumeric));
        }

        private void Begin(SteamLeaderboard_t handle)
        {
            if (current.Kind == JobKind.Download)
                downloadCall.Set(SteamUserStats.DownloadLeaderboardEntries(handle,
                    ELeaderboardDataRequest.k_ELeaderboardDataRequestGlobal, 1, Rankings.Capacity));
            else
                uploadCall.Set(SteamUserStats.UploadLeaderboardScore(handle,
                    ELeaderboardUploadScoreMethod.k_ELeaderboardUploadScoreMethodKeepBest,
                    current.Score, new[] { current.Secondary }, 1));
        }

        private void OnFound(LeaderboardFindResult_t result, bool failed)
        {
            if (failed || result.m_bLeaderboardFound == 0 || result.m_hSteamLeaderboard.m_SteamLeaderboard == 0)
            {
                Finish(null);
                return;
            }
            handles[current.Name] = result.m_hSteamLeaderboard;
            Begin(result.m_hSteamLeaderboard);
        }

        private void OnDownloaded(LeaderboardScoresDownloaded_t result, bool failed)
        {
            if (failed)
            {
                Finish(null);
                return;
            }
            var rows = new List<PublicRank>();
            int count = Math.Min(result.m_cEntryCount, Rankings.Capacity);
            for (int i = 0; i < count; i++)
            {
                var details = new int[1];
                if (!SteamUserStats.GetDownloadedLeaderboardEntry(result.m_hSteamLeaderboardEntries, i, out LeaderboardEntry_t entry, details, 1))
                    continue;
                string name = SteamFriends.GetFriendPersonaName(entry.m_steamIDUser);
                rows.Add(new PublicRank {
                    Rank = entry.m_nGlobalRank,
                    AccountId = entry.m_steamIDUser.m_SteamID.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Name = string.IsNullOrEmpty(name) ? "玩家" : name,
                    Primary = entry.m_nScore,
                    Secondary = entry.m_cDetails > 0 ? details[0] : 0
                });
            }
            Finish(rows);
        }

        private void OnUploaded(LeaderboardScoreUploaded_t result, bool failed) => Finish(null);

        private void Finish(IReadOnlyList<PublicRank> rows)
        {
            Action<IReadOnlyList<PublicRank>> done = current == null ? null : current.Done;
            current = null;
            busy = false;
            done?.Invoke(rows);
            Pump();
        }

        public void Dispose()
        {
            TryStore(true);
            ticketCallback?.Dispose();
            if(ticketCallback!=null && initialized) SteamUser.CancelAuthTicket(webHandle);
            overlay?.Dispose();
            findCall?.Dispose();
            downloadCall?.Dispose();
            uploadCall?.Dispose();
            if (initialized) SteamAPI.Shutdown();
            initialized = false;
        }
    }
}
