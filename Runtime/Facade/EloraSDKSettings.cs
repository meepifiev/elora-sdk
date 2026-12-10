using System.Collections.Generic;
using UnityEngine;

namespace Elora.SDK
{
    public class EloraSDKSettings : ScriptableObject
    {
        public const string ResourcePath = "EloraSDK/EloraSDKSettings";

        [SerializeField] private SdkConfiguration _activeConfiguration;
        [SerializeField] private float _initializationTimeoutSeconds = 15f;
        [SerializeField] private float _autosaveDelaySeconds = 2f;
        [SerializeField] private LogLevel _logLevel = LogLevel.All;
        [SerializeField] private Language _defaultLanguage = Language.English;
        [SerializeField] private List<Language> _supportedLanguages = new List<Language> { Language.English };
        [SerializeField] private List<LanguageReplacement> _languageReplacements = new List<LanguageReplacement>();
        [SerializeField] private List<ProductDefinition> _products = new List<ProductDefinition>();
        [SerializeField] private List<LeaderboardDefinition> _leaderboards = new List<LeaderboardDefinition>();
        [SerializeField] private List<FlagDefinition> _flags = new List<FlagDefinition>();
        [SerializeField] private bool _useSimulationInEditor = true;
        [SerializeField] private bool _pauseTimeScale = true;
        [SerializeField] private bool _pauseAudio = true;
        [SerializeField] private bool _disableEventSystemOnPause = true;
        [SerializeField] private bool _showCursorOnPause = true;
        [SerializeField] private bool _pauseRendering = true;
        [SerializeField] private bool _blockInputOnPause = true;

        public SdkConfiguration ActiveConfiguration
        {
            get => _activeConfiguration;
            internal set => _activeConfiguration = value;
        }

        public float InitializationTimeoutSeconds
        {
            get => _initializationTimeoutSeconds;
            internal set => _initializationTimeoutSeconds = value;
        }

        public float AutosaveDelaySeconds
        {
            get => _autosaveDelaySeconds;
            internal set => _autosaveDelaySeconds = value;
        }

        public LogLevel LogLevel
        {
            get => _logLevel;
            internal set => _logLevel = value;
        }

        public Language DefaultLanguage
        {
            get => _defaultLanguage;
            internal set => _defaultLanguage = value;
        }

        public bool UseSimulationInEditor
        {
            get => _useSimulationInEditor;
            internal set => _useSimulationInEditor = value;
        }

        public bool PauseTimeScale
        {
            get => _pauseTimeScale;
            internal set => _pauseTimeScale = value;
        }

        public bool PauseAudio
        {
            get => _pauseAudio;
            internal set => _pauseAudio = value;
        }

        public bool DisableEventSystemOnPause
        {
            get => _disableEventSystemOnPause;
            internal set => _disableEventSystemOnPause = value;
        }

        public bool PauseRendering
        {
            get => _pauseRendering;
            internal set => _pauseRendering = value;
        }

        public bool BlockInputOnPause
        {
            get => _blockInputOnPause;
            internal set => _blockInputOnPause = value;
        }

        public bool ShowCursorOnPause
        {
            get => _showCursorOnPause;
            internal set => _showCursorOnPause = value;
        }

        public List<Language> SupportedLanguages => _supportedLanguages;
        public List<LanguageReplacement> LanguageReplacements => _languageReplacements;
        public List<ProductDefinition> Products => _products;
        public List<LeaderboardDefinition> Leaderboards => _leaderboards;
        public List<FlagDefinition> Flags => _flags;
    }
}
