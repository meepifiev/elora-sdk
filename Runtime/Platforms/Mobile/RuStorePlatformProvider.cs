using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Mobile
{
    [Serializable]
    [ProviderPlatforms(PlatformId.RuStore)]
    public class RuStorePlatformProvider : MobilePlatformProvider
    {
        public override PlatformId Platform => PlatformId.RuStore;
    }
}
