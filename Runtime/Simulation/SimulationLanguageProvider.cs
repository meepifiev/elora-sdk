#if UNITY_EDITOR
using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Simulation
{
    public class SimulationLanguageProvider : ILanguageProvider
    {
        private readonly LanguageCodes _codes = new LanguageCodes();
        private readonly EloraSDKSettings _settings;
        private readonly SimulationSettings _simulation;

        public SimulationLanguageProvider(EloraSDKSettings settings, SimulationSettings simulation)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
        }

        public string LanguageCode => _codes.ToCode(_simulation.ResolveLanguage(_settings));

        public void Initialize(Action<ProviderState> onInitialized)
        {
            onInitialized(ProviderState.Ready);
        }
    }
}
#endif
