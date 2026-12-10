using System;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.YandexGames
{
    [Serializable]
    [ProviderPlatforms(PlatformId.YandexGames)]
    public class YandexGamesDataProvider : BridgeProviderBase, IDataProvider
    {
        private const int PlatformLimitBytes = 200 * 1024;
        private const int RecommendedLimitBytes = 100 * 1024;

        public int MaximumBytes => PlatformLimitBytes;
        public int RecommendedBytes => RecommendedLimitBytes;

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
