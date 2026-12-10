using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class Bootstrap : MonoBehaviour
    {
        private void Awake()
        {
            if (EloraSDK.IsCreated == false)
            {
                EloraSDK.Create();
            }

            EloraSDK.WhenReady(OnReady);
        }

        private void OnReady()
        {
            Debug.Log("Platform: " + EloraSDK.Platform.Current + ", language: " + EloraSDK.Language.Current);
            EloraSDK.GameEvents.GameReady();
        }
    }
}
