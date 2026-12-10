using System;
using UnityEngine;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.Facebook)]
    public class FacebookPlatformProvider : PortalPlatformProvider
    {
        [SerializeField] private string _interstitialPlacementId = "";
        [SerializeField] private string _rewardedPlacementId = "";
        [SerializeField] private string _bannerPlacementId = "";

        public override PlatformId Platform => PlatformId.Facebook;

        protected override void WriteSettings(BridgePayload settings)
        {
            settings.Set("interstitialPlacementId", _interstitialPlacementId).Set("rewardedPlacementId", _rewardedPlacementId).Set("bannerPlacementId", _bannerPlacementId);
        }
    }
}
