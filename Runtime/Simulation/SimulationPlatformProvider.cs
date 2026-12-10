#if UNITY_EDITOR
using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Simulation
{
    public class SimulationPlatformProvider : IPlatformProvider
    {
        private readonly SimulationSettings _settings;
        private SimulationTimer _timer;
        private bool _muted;

        public SimulationPlatformProvider(PlatformId platform, bool supportsPlatformMute, SimulationSettings settings)
        {
            Platform = platform;
            SupportsPlatformMute = supportsPlatformMute;
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public event Action<bool> PauseRequested;
        public event Action<bool> PlatformMuteChanged;

        public PlatformId Platform { get; }
        public string AppId => "editor";
        public DeviceType DeviceType => _settings.DeviceType;
        public bool SupportsPlatformMute { get; }
        public bool IsPlatformMuted => SupportsPlatformMute && _muted;
        public bool IsPlatformPaused { get; private set; }
        public SimulationSettings Settings => _settings;

        public void Initialize(Action<ProviderState> onInitialized)
        {
            SimulationBridge.RegisterPlatform(this);
            ProviderState state = _settings.SimulateInitializationFailure ? ProviderState.Failed : ProviderState.Ready;
            _timer = new SimulationTimer(_settings.InitializationDelaySeconds, () => onInitialized(state));
        }

        public void ShowContinuePrompt(Action onContinue)
        {
            onContinue?.Invoke();
        }

        public void SetPlatformPaused(bool paused)
        {
            if (IsPlatformPaused == paused)
            {
                return;
            }

            IsPlatformPaused = paused;
            PauseRequested?.Invoke(paused);
        }

        public void SetPlatformMuted(bool muted)
        {
            if (SupportsPlatformMute == false || _muted == muted)
            {
                return;
            }

            _muted = muted;
            PlatformMuteChanged?.Invoke(muted);
        }

        public void Dispose()
        {
            _timer?.Cancel();
            SimulationBridge.UnregisterPlatform(this);
        }
    }
}
#endif
