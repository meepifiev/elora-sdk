using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.Playgama)]
    public class PlaygamaPlatformProvider : PortalPlatformProvider
    {
        public override PlatformId Platform => PlatformId.Playgama;
    }
}
