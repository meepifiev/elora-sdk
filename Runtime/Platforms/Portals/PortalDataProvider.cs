using System;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.CrazyGames, PlatformId.Poki, PlatformId.GameDistribution, PlatformId.Y8, PlatformId.Lagged, PlatformId.Msn, PlatformId.Xiaomi, PlatformId.Facebook, PlatformId.Playgama, PlatformId.EloraGames)]
    public class PortalDataProvider : BridgeProviderBase, IDataProvider
    {
        private const int PlatformLimitBytes = 1024 * 1024;
        private const int RecommendedLimitBytes = 200 * 1024;

        public virtual int MaximumBytes => PlatformLimitBytes;
        public virtual int RecommendedBytes => RecommendedLimitBytes;

        public void Initialize(Action<ProviderState> onInitialized)
        {
            onInitialized(IsBridgeReady ? ProviderState.Ready : ProviderState.Failed);
        }

        public void Load(Action<DataLoadResult, string> onLoaded)
        {
            Call("data", "load", null, response =>
            {
                if (response.IsSuccess == false)
                {
                    onLoaded(DataLoadResult.Failed, "");
                    return;
                }

                bool loaded = response.GetString("result") == "loaded";
                onLoaded(loaded ? DataLoadResult.Loaded : DataLoadResult.Empty, loaded ? response.GetString("data") : "");
            });
        }

        public void Save(string serialized, Action<bool> onSaved)
        {
            Call("data", "save", new BridgePayload().Set("data", serialized), response => onSaved(response.IsSuccess));
        }
    }
}
