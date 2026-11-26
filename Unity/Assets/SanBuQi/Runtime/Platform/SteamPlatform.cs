using System;
using SanBuQi.Application;
using Steamworks;

namespace SanBuQi.Platform
{
    public sealed class SteamPlatform : IPlatformServices
    {
        private Callback<GameOverlayActivated_t> overlay;
        private bool initialized;
        public string AccountId { get; private set; }
        public bool OverlayActive { get; private set; }
        public SteamPlatform(uint appId)
        {
            if (appId == 0) throw new ArgumentException("Steam 构建需要正式 App ID。");
            if (SteamAPI.RestartAppIfNecessary(new AppId_t(appId)))
                throw new InvalidOperationException("Steam 正在重新启动游戏，请从 Steam 库启动。");
            if (!SteamAPI.Init()) throw new InvalidOperationException("Steam 初始化失败，请检查客户端与游戏所有权。");
            initialized = true;
            AccountId = SteamUser.GetSteamID().m_SteamID.ToString(System.Globalization.CultureInfo.InvariantCulture);
            overlay = Callback<GameOverlayActivated_t>.Create(value => OverlayActive = value.m_bActive != 0);
        }
        public void Tick() { if (initialized) SteamAPI.RunCallbacks(); }
        public void Dispose()
        {
            overlay?.Dispose(); overlay = null;
            if (initialized) SteamAPI.Shutdown();
            initialized = false;
        }
    }
}
