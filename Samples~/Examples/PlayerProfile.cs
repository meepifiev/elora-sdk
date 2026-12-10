using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class PlayerProfile : MonoBehaviour
    {
        private void Start()
        {
            EloraSDK.WhenReady(ShowProfile);
        }

        public void OnSignInClicked()
        {
            EloraSDK.Player.Authorize(success => ShowProfile());
        }

        private void ShowProfile()
        {
            if (EloraSDK.Player.IsAuthorized == false)
            {
                Debug.Log("Guest. Show the sign-in button.");
                return;
            }

            Debug.Log("Hello, " + EloraSDK.Player.Name + " (" + EloraSDK.Player.Id + ")");
        }
    }
}
