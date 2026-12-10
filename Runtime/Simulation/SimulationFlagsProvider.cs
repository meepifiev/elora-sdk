#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Elora.SDK.Providers;

namespace Elora.SDK.Simulation
{
    public class SimulationFlagsProvider : IFlagsProvider
    {
        private readonly SimulationSettings _settings;

        public SimulationFlagsProvider(SimulationSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public void Initialize(Action<ProviderState> onInitialized)
        {
            onInitialized(ProviderState.Ready);
        }

        public void Configure(IReadOnlyList<FlagDefinition> flags)
        {
        }

        public bool TryGetValue(string key, out string value)
        {
            return _settings.TryGetFlag(key, out value);
        }
    }
}
#endif
