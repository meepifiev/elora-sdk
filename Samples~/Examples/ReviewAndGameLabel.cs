using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class ReviewAndGameLabel : MonoBehaviour
    {
        public void OnThirdLevelCompleted()
        {
            if (EloraSDK.Review.CanRequest)
            {
                EloraSDK.Review.Request(left => Debug.Log("Review left: " + left));
            }
        }

        public void OnAddToDesktopClicked()
        {
            if (EloraSDK.GameLabel.CanShow)
            {
                EloraSDK.GameLabel.ShowDialog(added => Debug.Log("Game label added: " + added));
            }
        }
    }
}
