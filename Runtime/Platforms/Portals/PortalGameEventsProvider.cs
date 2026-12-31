using System;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.CrazyGames, PlatformId.Poki, PlatformId.GameDistribution, PlatformId.Y8, PlatformId.Lagged, PlatformId.Msn, PlatformId.Xiaomi, PlatformId.Facebook, PlatformId.Playgama, PlatformId.Telegram, PlatformId.EloraGames)]
    public class PortalGameEventsProvider : BridgeProviderBase, IGameEventsProvider
    {
        public void Initialize(Action<ProviderState> onInitialized)
        {
            onInitialized(IsBridgeReady ? ProviderState.Ready : ProviderState.Failed);
        }

        public void ReportGameReady()
        {
            Call("gameplay", "ready", null, _ => { });
        }

        public void ReportGameplayStart()
        {
            Call("gameplay", "start", null, _ => { });
        }

        public void ReportGameplayStop()
        {
            Call("gameplay", "stop", null, _ => { });
        }
    }
}
