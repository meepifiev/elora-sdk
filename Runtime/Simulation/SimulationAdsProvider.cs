#if UNITY_EDITOR
using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Simulation
{
    public class SimulationAdsProvider : IAdsProvider
    {
        private readonly SimulationSettings _settings;
        private readonly PlatformId _platform;

        public SimulationAdsProvider(bool supportsInterstitial, bool supportsRewarded, bool supportsBanner, PlatformId platform, SimulationSettings settings)
        {
            SupportsInterstitial = supportsInterstitial;
            SupportsRewarded = supportsRewarded;
            SupportsBanner = supportsBanner;
            _platform = platform;
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public bool SupportsInterstitial { get; }
        public bool SupportsRewarded { get; }
        public bool SupportsBanner { get; }
        public bool IsBannerVisible { get; private set; }
        public bool IsInterstitialReady => true;

        public void Initialize(Action<ProviderState> onInitialized)
        {
            onInitialized(ProviderState.Ready);
        }

        public void ShowInterstitial(Action<AdResult> onResult)
        {
            Show(false, "", _settings.InterstitialResult, onResult);
        }

        public void ShowRewarded(string rewardId, Action<AdResult> onResult)
        {
            Show(true, rewardId, _settings.RewardedResult, onResult);
        }

        public void ShowBanner()
        {
            IsBannerVisible = true;
        }

        public void HideBanner()
        {
            IsBannerVisible = false;
        }

        private void Show(bool rewarded, string rewardId, AdResult selectedResult, Action<AdResult> onResult)
        {
            if (_settings.AskAdResult && SimulationBridge.HasAdPresenter)
            {
                SimulationBridge.RequestAd(new SimulationAdRequest(rewarded, rewardId, _platform, onResult));
                return;
            }

            new SimulationTimer(_settings.AdDurationSeconds, () => onResult(selectedResult));
        }
    }
}
#endif
