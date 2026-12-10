#if UNITY_EDITOR
using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Simulation
{
    public class SimulationPlayerProvider : IPlayerProvider
    {
        private readonly SimulationSettings _settings;
        private bool _authorized;

        public SimulationPlayerProvider(SimulationSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public bool IsAuthorized => _authorized;
        public string Id => _settings.PlayerId;
        public string Name => _settings.PlayerName;
        public string AvatarUrl => "";

        public void Initialize(Action<ProviderState> onInitialized)
        {
            _authorized = _settings.Authorized;
            onInitialized(ProviderState.Ready);
        }

        public void Authorize(Action<bool> onResult)
        {
            _authorized = true;
            onResult(true);
        }
    }
}
#endif
