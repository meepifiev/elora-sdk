#if UNITY_EDITOR
using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Simulation
{
    public class SimulationLanguageProvider : ILanguageProvider
    {
        private readonly LanguageCodes _codes = new LanguageCodes();
        private readonly EloraSDKSettings _settings;

        public SimulationLanguageProvider(EloraSDKSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public string LanguageCode => _codes.ToCode(_settings.DefaultLanguage);

        public void Initialize(Action<ProviderState> onInitialized)
        {
            onInitialized(ProviderState.Ready);
        }
    }
}
#endif
