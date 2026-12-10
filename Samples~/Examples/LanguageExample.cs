using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class LanguageExample : MonoBehaviour
    {
        private void Start()
        {
            EloraSDK.WhenReady(OnReady);
        }

        private void OnDestroy()
        {
            if (EloraSDK.IsCreated)
            {
                EloraSDK.Language.Changed -= ApplyLanguage;
            }
        }

        public void OnRussianClicked()
        {
            EloraSDK.Language.Set(Language.Russian);
        }

        private void OnReady()
        {
            EloraSDK.Language.Changed += ApplyLanguage;
            ApplyLanguage(EloraSDK.Language.Current);
        }

        private void ApplyLanguage(Language language)
        {
            Debug.Log("Show texts in " + language);
        }
    }
}
