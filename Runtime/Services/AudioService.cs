using System;
using Elora.SDK.Providers;
using UnityEngine;

namespace Elora.SDK.Services
{
    public class AudioService : ModuleBase, IAudio
    {
        private const float DefaultVolume = 1f;

        private readonly IPlatformProvider _platformProvider;
        private readonly PauseService _pause;
        private readonly bool _pauseAudio;
        private float _volume = DefaultVolume;
        private bool _paused;

        public AudioService(IPlatformProvider platformProvider, PauseService pause, bool pauseAudio, SdkLogger logger) : base(logger)
        {
            _platformProvider = platformProvider ?? throw new ArgumentNullException(nameof(platformProvider));
            _pause = pause ?? throw new ArgumentNullException(nameof(pause));
            _pauseAudio = pauseAudio;
            _pause.Changed += OnPauseChanged;
            _platformProvider.PlatformMuteChanged += OnPlatformMuteChanged;
        }

        public event Action<bool> PlatformMuteChanged;

        public float Volume
        {
            get => _volume;
            set
            {
                if (value < 0f || value > 1f)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _volume = value;
                Apply();
            }
        }

        public bool Paused
        {
            get => _paused;
            set
            {
                _paused = value;
                Apply();
            }
        }

        public bool IsPlatformMuted => _platformProvider.SupportsPlatformMute && _platformProvider.IsPlatformMuted;

        internal override string ModuleName => "Audio";

        internal override void Initialize()
        {
            Apply();

            if (IsPlatformMuted)
            {
                Logger.Information("Platform audio is disabled, the game stays silent until the platform enables it.");
            }

            SetState(ModuleState.Ready);
        }

        internal override void Dispose()
        {
            _pause.Changed -= OnPauseChanged;
            _platformProvider.PlatformMuteChanged -= OnPlatformMuteChanged;
            AudioListener.pause = false;
            AudioListener.volume = DefaultVolume;
        }

        private void Apply()
        {
            bool systemPaused = _pauseAudio && _pause.IsPaused;
            AudioListener.pause = systemPaused || _paused;
            AudioListener.volume = systemPaused || IsPlatformMuted ? 0f : _volume;
        }

        private void OnPauseChanged(bool paused)
        {
            Apply();
        }

        private void OnPlatformMuteChanged(bool muted)
        {
            Apply();
            Logger.Information(muted ? "Platform audio is disabled." : "Platform audio is enabled.");
            PlatformMuteChanged?.Invoke(muted);
        }
    }
}
