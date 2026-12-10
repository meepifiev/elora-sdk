using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class PlatformChecks : MonoBehaviour
    {
        [SerializeField] private GameObject _shopButton;
        [SerializeField] private GameObject _leaderboardButton;
        [SerializeField] private GameObject _touchControls;

        private void Start()
        {
            EloraSDK.WhenReady(OnReady);
        }

        private void OnReady()
        {
            _shopButton.SetActive(EloraSDK.Platform.Supports(Capability.Purchases));
            _leaderboardButton.SetActive(EloraSDK.Platform.Supports(Capability.LeaderboardsLoad));
            _touchControls.SetActive(EloraSDK.Device.IsMobile);
        }
    }
}
