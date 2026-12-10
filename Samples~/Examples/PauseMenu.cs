using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject _menu;

        private void Start()
        {
            EloraSDK.WhenReady(() => EloraSDK.Pause.Changed += OnSystemPauseChanged);
        }

        private void OnDestroy()
        {
            if (EloraSDK.IsCreated)
            {
                EloraSDK.Pause.Changed -= OnSystemPauseChanged;
            }
        }

        public void Open()
        {
            _menu.SetActive(true);
            EloraSDK.Time.Scale = 0f;
            EloraSDK.Audio.Paused = true;
            EloraSDK.GameEvents.GameplayStopped();
        }

        public void Close()
        {
            _menu.SetActive(false);
            EloraSDK.Time.Scale = 1f;
            EloraSDK.Audio.Paused = false;
            EloraSDK.GameEvents.GameplayStarted();
        }

        private void OnSystemPauseChanged(bool paused)
        {
            Debug.Log(paused ? "Paused by an ad, a purchase or the portal." : "Resumed.");
        }
    }
}
