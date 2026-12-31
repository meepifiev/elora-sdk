using System;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.CrazyGames, PlatformId.Poki, PlatformId.GameDistribution, PlatformId.Y8, PlatformId.Lagged, PlatformId.Msn, PlatformId.Xiaomi, PlatformId.Facebook, PlatformId.Playgama, PlatformId.Telegram, PlatformId.EloraGames)]
    public class PortalLanguageProvider : BridgeProviderBase, ILanguageProvider
    {
        public string LanguageCode { get; private set; } = "";

        public void Initialize(Action<ProviderState> onInitialized)
        {
            InitializeWith("platform", "description", onInitialized, response => LanguageCode = response.GetString("language"));
        }
    }
}
