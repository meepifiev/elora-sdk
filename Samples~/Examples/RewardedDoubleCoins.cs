using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class RewardedDoubleCoins : MonoBehaviour
    {
        private const string CoinsKey = "Coins";
        private const string RewardId = "double_coins";

        public void OnDoubleCoinsClicked()
        {
            if (EloraSDK.Ads.IsRewardedSupported == false || EloraSDK.Ads.IsShowing)
            {
                return;
            }

            EloraSDK.Ads.ShowRewarded(RewardId, OnRewardedFinished);
        }

        private void OnRewardedFinished(AdResult result)
        {
            if (result != AdResult.Rewarded)
            {
                Debug.Log("No reward: " + result);
                return;
            }

            int coins = EloraSDK.Data.GetInt(CoinsKey);
            EloraSDK.Data.SetInt(CoinsKey, coins * 2);
            EloraSDK.Data.Save();
        }
    }
}
