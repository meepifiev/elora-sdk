using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class FlagsExample : MonoBehaviour
    {
        private const string InterstitialIntervalFlag = "interstitial_interval";
        private const string NewShopFlag = "new_shop";

        private void Start()
        {
            EloraSDK.WhenReady(Apply);
        }

        private void Apply()
        {
            int interval = EloraSDK.Flags.GetInt(InterstitialIntervalFlag, 90);
            bool newShop = EloraSDK.Flags.GetBool(NewShopFlag);
            Debug.Log("Interstitial every " + interval + " s, new shop " + newShop);
        }
    }
}
