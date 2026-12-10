using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.Poki)]
    public class PokiPlatformProvider : PortalPlatformProvider
    {
        public override PlatformId Platform => PlatformId.Poki;
    }
}
