using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class LevelTransitionAds : MonoBehaviour
    {
        public void OnLevelCompleted()
        {
            EloraSDK.Ads.ShowInterstitial(result => LoadNextLevel());
        }

        public void OnMainMenuOpened()
        {
            if (EloraSDK.Ads.IsBannerSupported)
            {
                EloraSDK.Ads.ShowBanner();
            }
        }

        public void OnMainMenuClosed()
        {
            EloraSDK.Ads.HideBanner();
        }

        private void LoadNextLevel()
        {
            Debug.Log("Load the next level here.");
        }
    }
}
