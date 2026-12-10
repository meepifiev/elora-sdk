using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.CrazyGames)]
    public class CrazyGamesPlatformProvider : PortalPlatformProvider
    {
        public override PlatformId Platform => PlatformId.CrazyGames;
    }
}
