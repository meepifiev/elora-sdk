using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class VolumeSettings : MonoBehaviour
    {
        private const string VolumeKey = "Volume";

        private void Start()
        {
            EloraSDK.WhenReady(OnReady);
        }

        private void OnDestroy()
        {
            if (EloraSDK.IsCreated)
            {
                EloraSDK.Audio.PlatformMuteChanged -= OnPlatformMuteChanged;
            }
        }

        public void OnVolumeChanged(float volume)
        {
            EloraSDK.Audio.Volume = volume;
            EloraSDK.Data.SetFloat(VolumeKey, volume);
        }

        private void OnReady()
        {
            EloraSDK.Audio.Volume = EloraSDK.Data.GetFloat(VolumeKey, 1f);
            EloraSDK.Audio.PlatformMuteChanged += OnPlatformMuteChanged;
        }

        private void OnPlatformMuteChanged(bool muted)
        {
            Debug.Log(muted ? "The portal muted the game." : "The portal unmuted the game.");
        }
    }
}
