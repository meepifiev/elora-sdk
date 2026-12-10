using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class GameplayEvents : MonoBehaviour
    {
        public void OnLevelStarted()
        {
            EloraSDK.GameEvents.GameplayStarted();
        }

        public void OnPlayerDied()
        {
            EloraSDK.GameEvents.GameplayStopped();
        }

        public void OnRestartClicked()
        {
            EloraSDK.GameEvents.GameplayRestarted();
        }
    }
}
