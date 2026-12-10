using Elora.SDK.Editor.Configuration;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Elora.SDK.Editor.Build
{
    public class TemplateBuildProcessor : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        private readonly TemplateService _template = new TemplateService();
        private readonly SettingsAssetService _settings = new SettingsAssetService();
        private readonly PlatformBridgeFilter _bridges = new PlatformBridgeFilter();
        private readonly PlatformBuildFiles _files = new PlatformBuildFiles();

        private const string OutdatedMessage = "Elora SDK: the WebGL template is outdated. Open Elora SDK › Toolkit › Template and press Reinstall.";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.WebGL)
            {
                return;
            }

            _bridges.Register();

            if (_template.IsSelected && _template.IsOutdated)
            {
                throw new BuildFailedException(OutdatedMessage);
            }
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.WebGL || _template.IsSelected == false)
            {
                return;
            }

            EloraSDKSettings settings = _settings.Find();
            SdkConfiguration configuration = settings == null ? null : settings.ActiveConfiguration;
            int buildNumber = SessionState.GetInt(TemplateService.BuildNumberKey, EloraSDKEditorSettings.instance.BuildNumber);
            bool development = EloraSDKEditorSettings.instance.DevelopmentBuild;
            _files.Write(settings, report.summary.outputPath);
            _template.CopyImages(EloraSDKEditorSettings.instance, report.summary.outputPath);
            _template.Substitute(report.summary.outputPath, _template.Values(EloraSDKEditorSettings.instance, configuration, buildNumber, development));
        }
    }
}
