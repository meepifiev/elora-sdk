using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.EloraGames)]
    public class EloraGamesPlatformProvider : PortalPlatformProvider
    {
        public override PlatformId Platform => PlatformId.EloraGames;
    }
}
