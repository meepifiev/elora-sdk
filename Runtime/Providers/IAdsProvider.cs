using System;

namespace Elora.SDK.Providers
{
    public interface IAdsProvider : IProvider
    {
        bool SupportsInterstitial { get; }
        bool SupportsRewarded { get; }
        bool SupportsBanner { get; }
        bool IsBannerVisible { get; }
        bool IsInterstitialReady { get; }

        void ShowInterstitial(Action<AdResult> onResult);
        void ShowRewarded(string rewardId, Action<AdResult> onResult);
        void ShowBanner();
        void HideBanner();
    }
}
