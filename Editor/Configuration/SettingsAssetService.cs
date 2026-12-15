using System.IO;
using UnityEditor;
using UnityEngine;

namespace Elora.SDK.Editor.Configuration
{
    public class SettingsAssetService
    {
        public const string SettingsAssetPath = "Assets/Resources/EloraSDK/EloraSDKSettings.asset";
        public const string ConfigurationsFolder = "Assets/Settings/EloraSDK/Configurations";

        private readonly ProviderDefaults _defaults = new ProviderDefaults();
        private readonly DefineSymbolService _defineSymbols = new DefineSymbolService();
        private readonly PresetDefaults _presetDefaults = new PresetDefaults();
        private readonly PlayerSettingsPresetService _presets = new PlayerSettingsPresetService();
        private readonly PlatformCatalog _platforms = new PlatformCatalog();

        public EloraSDKSettings Find()
        {
            return AssetDatabase.LoadAssetAtPath<EloraSDKSettings>(SettingsAssetPath);
        }

        public EloraSDKSettings GetOrCreate()
        {
            EloraSDKSettings settings = Find();

            if (settings != null)
            {
                return settings;
            }

            EnsureFolder(Path.GetDirectoryName(SettingsAssetPath));
            settings = ScriptableObject.CreateInstance<EloraSDKSettings>();
            AssetDatabase.CreateAsset(settings, SettingsAssetPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        public SdkConfiguration CreateConfiguration(PlatformId platform, string displayName)
        {
            EnsureFolder(ConfigurationsFolder);
            SdkConfiguration configuration = ScriptableObject.CreateInstance<SdkConfiguration>();
            configuration.DisplayName = displayName;
            configuration.Platform = platform;
            _defaults.Apply(configuration, platform);
            _presetDefaults.Apply(configuration.PlayerSettings, platform);

            string assetPath = AssetDatabase.GenerateUniqueAssetPath(ConfigurationsFolder + "/" + SanitizeFileName(displayName) + ".asset");
            AssetDatabase.CreateAsset(configuration, assetPath);
            AssetDatabase.SaveAssets();
            return configuration;
        }

        public void Activate(EloraSDKSettings settings, SdkConfiguration configuration)
        {
            settings.ActiveConfiguration = configuration;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            BuildTarget target = configuration == null ? BuildTarget.WebGL : _platforms.TargetOf(configuration.Platform);
            _defineSymbols.Apply(configuration == null ? "" : configuration.DefineSymbol, target);

            if (configuration != null && target == BuildTarget.WebGL)
            {
                _presets.Apply(configuration.PlayerSettings);
            }
        }

        private void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private string SanitizeFileName(string name)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string result = string.IsNullOrWhiteSpace(name) ? "Configuration" : name.Trim();

            foreach (char character in invalid)
            {
                result = result.Replace(character, '_');
            }

            return result.Replace(' ', '_');
        }
    }
}
