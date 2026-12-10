using System;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.YandexGames
{
    [Serializable]
    [ProviderPlatforms(PlatformId.YandexGames)]
    public class YandexGamesReviewProvider : BridgeProviderBase, IReviewProvider
    {
        public bool CanRequest { get; private set; }

        public void Initialize(Action<ProviderState> onInitialized)
        {
            InitializeWith("review", "canRequest", onInitialized, response => CanRequest = response.GetBool("value"));
        }

        public void Request(Action<bool> onResult)
        {
            Call("review", "request", null, response =>
            {
                CanRequest = false;
                onResult(response.IsSuccess && response.GetBool("sent"));
            });
        }
    }
}
