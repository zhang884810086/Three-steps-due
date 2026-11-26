using SanBuQi.Application;

namespace SanBuQi.Platform
{
    public sealed class LocalPlatform : IPlatformServices
    {
        public string AccountId => "local";
        public bool OverlayActive => false;
        public void Tick() { }
        public void Dispose() { }
    }
}
