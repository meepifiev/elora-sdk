using System;
using UnityEngine;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.CrazyGames, PlatformId.Poki, PlatformId.GameDistribution, PlatformId.Y8, PlatformId.Lagged, PlatformId.Msn, PlatformId.Xiaomi, PlatformId.Facebook, PlatformId.Playgama, PlatformId.Telegram, PlatformId.EloraGames)]
    public class PortalAdsProvider : BridgeProviderBase, IAdsProvider
    {
#if UNITY_EDITOR
        // A portal tells what it offers only when it answers. There is no portal in the editor, so the simulation shows ads.
        private const bool OfferedBeforeAnswer = true;
#else
        private const bool OfferedBeforeAnswer = false;
#endif

        [SerializeField] private int _minimumInterstitialIntervalSeconds = 60;
        [SerializeField] private bool _stickyBanner;

        private DateTime _lastInterstitial = DateTime.MinValue;

        public bool SupportsInterstitial { get; private set; } = OfferedBeforeAnswer;
        public bool SupportsRewarded { get; private set; } = OfferedBeforeAnswer;
        public bool SupportsBanner { get; private set; }
        public bool IsBannerVisible { get; private set; }
        public int MinimumInterstitialIntervalSeconds
        {
            get => _minimumInterstitialIntervalSeconds;
            set => _minimumInterstitialIntervalSeconds = Math.Max(0, value);
        }

        public bool IsInterstitialReady => (DateTime.UtcNow - _lastInterstitial).TotalSeconds >= _minimumInterstitialIntervalSeconds;

        public void Initialize(Action<ProviderState> onInitialized)
        {
            InitializeWith("ads", "initialize", onInitialized, response =>
            {
                SupportsInterstitial = response.GetBool("interstitial");
                SupportsRewarded = response.GetBool("rewarded");
                SupportsBanner = response.GetBool("banner");

                if (_stickyBanner && SupportsBanner)
                {
                    ShowBanner();
                }
            });
        }

        public void ShowInterstitial(Action<AdResult> onResult)
        {
            Call("ads", "showInterstitial", null, response =>
            {
                bool shown = response.IsSuccess && response.GetString("result") == "shown";

                if (shown)
                {
                    _lastInterstitial = DateTime.UtcNow;
                }

                onResult(response.IsSuccess == false ? AdResult.Failed : shown ? AdResult.Shown : AdResult.NotShown);
            });
        }

        public void ShowRewarded(string rewardId, Action<AdResult> onResult)
        {
            Call("ads", "showRewarded", new BridgePayload().Set("rewardId", rewardId), response =>
            {
                if (response.IsSuccess == false)
                {
                    onResult(AdResult.Failed);
                    return;
                }

                switch (response.GetString("result"))
                {
                    case "rewarded":
                        onResult(AdResult.Rewarded);
                        break;

                    case "closed":
                        onResult(AdResult.Closed);
                        break;

                    default:
                        onResult(AdResult.NotShown);
                        break;
                }
            });
        }

        public void ShowBanner()
        {
            Call("ads", "showBanner", null, response => IsBannerVisible = response.IsSuccess && response.GetBool("visible"));
        }

        public void HideBanner()
        {
            Call("ads", "hideBanner", null, _ => IsBannerVisible = false);
        }
    }
}
