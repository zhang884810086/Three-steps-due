using System;
using System.Collections.Generic;
using SanBuQi.Application;

namespace SanBuQi.Platform
{
    public sealed class LocalPlatform : IPlatformServices
    {
        public string AccountId => "local";
        public bool OverlayActive => false;
        public bool RankOnline => false;
        public void Tick() { }
        public void DownloadRanks(string steamName, Action<IReadOnlyList<PublicRank>> done) { }
        public void SubmitRank(string steamName, int score, int secondary) { }
        public void OfferAchievements(IReadOnlyList<string> ids) { }
        public void Dispose() { }
    }
}
