using System;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.CrazyGames, PlatformId.Y8, PlatformId.Lagged, PlatformId.Msn, PlatformId.Facebook, PlatformId.Playgama, PlatformId.Telegram, PlatformId.EloraGames)]
    public class PortalPlayerProvider : BridgeProviderBase, IPlayerProvider
    {
        public bool IsAuthorized { get; private set; }
        public string Id { get; private set; } = "";
        public string Name { get; private set; } = "";
        public string AvatarUrl { get; private set; } = "";

        public void Initialize(Action<ProviderState> onInitialized)
        {
            InitializeWith("player", "profile", onInitialized, ApplyProfile);
        }

        public void Authorize(Action<bool> onResult)
        {
            Call("player", "authorize", null, response =>
            {
                if (response.IsSuccess)
                {
                    ApplyProfile(response);
                }

                onResult(IsAuthorized);
            });
        }

        private void ApplyProfile(BridgeResponse response)
        {
            IsAuthorized = response.GetBool("authorized");
            Id = response.GetString("id");
            Name = response.GetString("name");
            AvatarUrl = response.GetString("avatar");
        }
    }
}
