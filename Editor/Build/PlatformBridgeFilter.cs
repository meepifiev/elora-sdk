using Elora.SDK.Editor.Configuration;
using UnityEditor;

namespace Elora.SDK.Editor.Build
{
    [InitializeOnLoad]
    public class PlatformBridgeFilter
    {
        private readonly SettingsAssetService _settings = new SettingsAssetService();
        private readonly PlatformCatalog _platforms = new PlatformCatalog();

        static PlatformBridgeFilter()
        {
            EditorApplication.delayCall += new PlatformBridgeFilter().Register;
        }

        public void Register()
        {
            foreach (PlatformDescriptor descriptor in _platforms.All)
            {
                PlatformId platform = descriptor.Platform;

                if (AssetImporter.GetAtPath(descriptor.BridgePath) is PluginImporter importer)
                {
                    importer.SetIncludeInBuildDelegate(pluginPath => IsIncluded(platform, ActivePlatform()));
                }
            }
        }

        public bool IsIncluded(PlatformId bridgePlatform, PlatformId activePlatform)
        {
            return bridgePlatform == activePlatform;
        }

        private PlatformId ActivePlatform()
        {
            EloraSDKSettings settings = _settings.Find();
            return settings == null || settings.ActiveConfiguration == null ? PlatformId.Editor : settings.ActiveConfiguration.Platform;
        }
    }
}
