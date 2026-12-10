using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Net;
using UnityEditor;
using UnityEngine;

namespace Elora.SDK.Editor.Configuration
{
    public class TemplateService
    {
        public const string TemplateName = "EloraSDK";
        public const string TemplateFolder = "Assets/WebGLTemplates/EloraSDK";
        public const string TemplateSetting = "PROJECT:EloraSDK";

        private const string PackagePath = "Packages/com.elora.sdk";
        private const string TemplatesRoot = "Assets/WebGLTemplates";
        private const string UnityDefaultTemplate = "APPLICATION:Default";
        private const string PackageTemplateFolder = "Editor/Template~/EloraSDK";
        public const string DefaultLogoPath = "Packages/com.elora.sdk/Editor/Toolkit/Icons/Brand/elorasdk-template-logo.png";
        public const string JtlStudioLogoPath = "Packages/com.elora.sdk/Editor/Toolkit/Icons/Brand/jtlstudio-template-logo.png";

        public const string BuildNumberKey = "EloraSDK.Template.BuildNumber";

        private const string DataFolder = "TemplateData";
        private const string IndexFile = "index.html";
        private const string LogoName = "logo";
        private const string LoaderBackgroundName = "loader-background";
        private const string PageBackgroundName = "page-background";
        private const string TokenMark = "%";
        private const string VariablePrefix = "ELORASDK_";
        private const string MetaExtension = ".meta";
        private const string CustomKeysProperty = "templateCustomKeys";
        private readonly string[] _imageExtensions = { ".png", ".jpg" };
        private readonly PlatformCatalog _platforms = new PlatformCatalog();

        public bool IsInstalled => File.Exists(Path.Combine(TemplateFolder, "index.html"));

        public void Install()
        {
            Copy(PackageTemplatePath(), TemplateFolder);
            AssetDatabase.Refresh();
            PlayerSettings.WebGL.template = TemplateSetting;
            RemoveLegacyVariables();
        }

        public bool IsOutdated
        {
            get
            {
                if (IsInstalled == false)
                {
                    return false;
                }

                string source = PackageTemplatePath();

                foreach (string file in PackageFiles(source))
                {
                    string target = Path.Combine(TemplateFolder, RelativePath(source, file));

                    if (File.Exists(target) == false || SameContent(file, target) == false)
                    {
                        return true;
                    }
                }

                return StaleImages(source).Count > 0;
            }
        }

        public void Update()
        {
            string source = PackageTemplatePath();

            foreach (string stale in StaleImages(source))
            {
                File.Delete(stale);

                if (File.Exists(stale + MetaExtension))
                {
                    File.Delete(stale + MetaExtension);
                }
            }

            foreach (string file in PackageFiles(source))
            {
                string target = Path.Combine(TemplateFolder, RelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
            }

            RemoveLegacyVariables();
            AssetDatabase.Refresh();
        }

        public void Uninstall()
        {
            if (AssetDatabase.IsValidFolder(TemplateFolder))
            {
                AssetDatabase.DeleteAsset(TemplateFolder);
            }

            if (AssetDatabase.IsValidFolder(TemplatesRoot) && AssetDatabase.FindAssets("", new[] { TemplatesRoot }).Length == 0)
            {
                AssetDatabase.DeleteAsset(TemplatesRoot);
            }

            if (PlayerSettings.WebGL.template == TemplateSetting)
            {
                PlayerSettings.WebGL.template = UnityDefaultTemplate;
            }

            AssetDatabase.Refresh();
        }

        public bool IsSelected => IsInstalled && PlayerSettings.WebGL.template == TemplateSetting;

        public void CopyImages(EloraSDKEditorSettings settings, string outputFolder)
        {
            string dataFolder = Path.Combine(outputFolder, DataFolder);
            Directory.CreateDirectory(dataFolder);
            PrepareImage(LogoTexture(settings), dataFolder, LogoName);
            PrepareImage(ImageOf(settings.LoaderBackground), dataFolder, LoaderBackgroundName);
            PrepareImage(PageFollowsLoader(settings) ? null : ImageOf(settings.PageBackground), dataFolder, PageBackgroundName);
        }

        public Dictionary<string, string> Values(EloraSDKEditorSettings settings, SdkConfiguration configuration, int buildNumber, bool development)
        {
            PlatformId platform = configuration == null ? PlatformId.Editor : configuration.Platform;
            Texture2D logo = LogoTexture(settings);

            return new Dictionary<string, string>
            {
                { "ELORASDK_PLATFORM", PlatformKey(platform) },
                { "ELORASDK_PLATFORM_HEAD", PlatformHead(platform) },
                { "ELORASDK_PAGE_BACKGROUND", PageCss(settings) },
                { "ELORASDK_LOADER_BACKGROUND", settings.LoaderBackground.ToCss(ImageFileName(ImageOf(settings.LoaderBackground), LoaderBackgroundName)) },
                { "ELORASDK_LOGO_FILE", ImageFileName(logo, LogoName) },
                { "ELORASDK_LOGO_SIZE", settings.LogoSize.ToString(CultureInfo.InvariantCulture) },
                { "ELORASDK_LOGO_DISPLAY", logo != null ? "block" : "none" },
                { "ELORASDK_PROGRESS_FILL", Css(settings.ProgressFill) },
                { "ELORASDK_PROGRESS_FILL_TO", Css(settings.ProgressGradient ? settings.ProgressFillTo : settings.ProgressFill) },
                { "ELORASDK_PROGRESS_TRACK", Css(settings.ProgressTrack) },
                { "ELORASDK_PROGRESS_BORDER_WIDTH", settings.ProgressBorderWidth.ToString(CultureInfo.InvariantCulture) },
                { "ELORASDK_PROGRESS_BORDER_COLOR", Css(settings.ProgressBorderColor) },
                { "ELORASDK_PROGRESS_PADDING", settings.ProgressPadding.ToString(CultureInfo.InvariantCulture) },
                { "ELORASDK_PROGRESS_WIDTH", settings.ProgressWidthPercent.ToString(CultureInfo.InvariantCulture) },
                { "ELORASDK_PROGRESS_HEIGHT", settings.ProgressHeight.ToString(CultureInfo.InvariantCulture) },
                { "ELORASDK_PROGRESS_RADIUS", settings.ProgressRadius.ToString(CultureInfo.InvariantCulture) },
                { "ELORASDK_PROGRESS_STYLE", settings.ProgressStyle.ToString().ToLowerInvariant() },
                { "ELORASDK_PROGRESS_RING_SIZE", settings.ProgressRingSize.ToString(CultureInfo.InvariantCulture) },
                { "ELORASDK_PROGRESS_POSITION", settings.ProgressAtBottom ? "bottom" : "logo" },
                { "ELORASDK_TEXT_COLOR", Css(settings.TextColor) },
                { "ELORASDK_LOADING_TEXT", WebUtility.HtmlEncode(settings.LoadingText) },
                { "ELORASDK_ASPECT", settings.FixedAspect ? settings.AspectRatio : "free" },
                { "ELORASDK_ASPECT_MOBILE", settings.FixedAspect && settings.FreeAspectOnMobile ? "free" : "same" },
                { "ELORASDK_DPR_DESKTOP", PixelRatio(settings.DesktopPixelRatioMode, settings.DesktopPixelRatio) },
                { "ELORASDK_DPR_MOBILE", PixelRatio(settings.MobilePixelRatioMode, settings.MobilePixelRatio) },
                { "ELORASDK_DEV_BADGE", development ? "DEV · b" + buildNumber.ToString(CultureInfo.InvariantCulture) + " · " + PlatformName(platform) + " · v" + EloraSDK.Version : "" }
            };
        }

        public void Substitute(string outputFolder, Dictionary<string, string> values)
        {
            string index = Path.Combine(outputFolder, IndexFile);

            if (File.Exists(index) == false)
            {
                throw new FileNotFoundException(index);
            }

            string html = File.ReadAllText(index);

            foreach (KeyValuePair<string, string> value in values)
            {
                html = html.Replace(TokenMark + value.Key + TokenMark, value.Value ?? "");
            }

            File.WriteAllText(index, html);
        }

        public bool PageFollowsLoader(EloraSDKEditorSettings settings)
        {
            return settings.FixedAspect && settings.PageUsesLoaderBackground;
        }

        private string PageCss(EloraSDKEditorSettings settings)
        {
            return PageFollowsLoader(settings)
                ? settings.LoaderBackground.ToCss(ImageFileName(ImageOf(settings.LoaderBackground), LoaderBackgroundName))
                : settings.PageBackground.ToCss(ImageFileName(ImageOf(settings.PageBackground), PageBackgroundName));
        }

        private Texture2D ImageOf(TemplateBackground background)
        {
            return background.Kind == BackgroundKind.Image ? background.Image : null;
        }

        private void PrepareImage(Texture2D texture, string dataFolder, string baseName)
        {
            foreach (string extension in _imageExtensions)
            {
                string stale = Path.Combine(dataFolder, baseName + extension);

                if (File.Exists(stale))
                {
                    File.Delete(stale);
                }
            }

            if (texture != null)
            {
                CopyTexture(texture, Path.Combine(dataFolder, ImageFileName(texture, baseName)));
            }
        }

        private string ImageFileName(Texture2D texture, string baseName)
        {
            string source = SourcePath(texture);
            string extension = Path.GetExtension(source).ToLowerInvariant();
            return baseName + (extension == ".jpg" || extension == ".jpeg" ? ".jpg" : ".png");
        }

        private string SourcePath(Texture2D texture)
        {
            if (texture == null)
            {
                return "";
            }

            string assetPath = AssetDatabase.GetAssetPath(texture);
            return string.IsNullOrEmpty(assetPath) ? "" : FileUtil.GetPhysicalPath(assetPath);
        }

        private void RemoveLegacyVariables()
        {
            PropertyInfo property = typeof(PlayerSettings).GetProperty(CustomKeysProperty, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

            if (property == null || property.GetValue(null) is string[] keys == false)
            {
                return;
            }

            List<string> kept = new List<string>();

            foreach (string key in keys)
            {
                if (key.StartsWith(VariablePrefix) == false)
                {
                    kept.Add(key);
                }
            }

            if (kept.Count != keys.Length)
            {
                property.SetValue(null, kept.ToArray());
            }
        }

        private string Css(Color color)
        {
            return color.a >= 0.999f ? "#" + ColorUtility.ToHtmlStringRGB(color) : "#" + ColorUtility.ToHtmlStringRGBA(color);
        }

        private string PlatformKey(PlatformId platform)
        {
            PlatformDescriptor descriptor = _platforms.Find(platform);
            return descriptor == null ? "editor" : descriptor.Key;
        }

        private string PlatformName(PlatformId platform)
        {
            PlatformDescriptor descriptor = _platforms.Find(platform);
            return descriptor == null ? "Editor" : descriptor.Name;
        }

        private string PlatformHead(PlatformId platform)
        {
            PlatformDescriptor descriptor = _platforms.Find(platform);
            return descriptor == null ? "" : descriptor.Head;
        }

        private string PixelRatio(PixelRatioMode mode, float value)
        {
            string number = value.ToString("0.##", CultureInfo.InvariantCulture);

            switch (mode)
            {
                case PixelRatioMode.Fixed:
                    return number;

                case PixelRatioMode.AutoWithLimit:
                    return "max:" + number;

                default:
                    return "auto";
            }
        }

        public Texture2D DefaultLogo => AssetDatabase.LoadAssetAtPath<Texture2D>(DefaultLogoPath);

        public Texture2D LogoTexture(EloraSDKEditorSettings settings)
        {
            switch (settings.LogoMode)
            {
                case LogoMode.Custom:
                    return settings.Logo;

                case LogoMode.Default:
                    return DefaultLogo;

                case LogoMode.JtlStudio:
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(JtlStudioLogoPath);

                default:
                    return null;
            }
        }

        private bool CopyTexture(Texture2D texture, string destination)
        {
            if (texture == null)
            {
                return false;
            }

            string source = SourcePath(texture);

            if (string.IsNullOrEmpty(source) || File.Exists(source) == false)
            {
                return false;
            }

            string extension = Path.GetExtension(source).ToLowerInvariant();

            if (extension == ".png" || extension == ".jpg" || extension == ".jpeg")
            {
                File.Copy(source, destination, true);
                return true;
            }

            Texture2D readable = new Texture2D(2, 2);

            if (readable.LoadImage(File.ReadAllBytes(source)) == false)
            {
                UnityEngine.Object.DestroyImmediate(readable);
                return false;
            }

            File.WriteAllBytes(destination, readable.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(readable);
            return true;
        }

        private string PackageTemplatePath()
        {
            UnityEditor.PackageManager.PackageInfo package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(PackagePath);
            string root = package == null ? Path.GetFullPath(PackagePath) : package.resolvedPath;
            string source = Path.Combine(root, PackageTemplateFolder);

            if (Directory.Exists(source) == false)
            {
                throw new DirectoryNotFoundException(PackageTemplateFolder);
            }

            return source;
        }

        private List<string> PackageFiles(string source)
        {
            List<string> files = new List<string>();

            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(MetaExtension, StringComparison.OrdinalIgnoreCase) == false)
                {
                    files.Add(file);
                }
            }

            return files;
        }

        private List<string> StaleImages(string source)
        {
            List<string> stale = new List<string>();
            string installedData = Path.Combine(TemplateFolder, DataFolder);

            if (Directory.Exists(installedData) == false)
            {
                return stale;
            }

            foreach (string file in Directory.GetFiles(installedData))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                bool image = name == LogoName || name == LoaderBackgroundName || name == PageBackgroundName;

                if (image && file.EndsWith(MetaExtension, StringComparison.OrdinalIgnoreCase) == false && File.Exists(Path.Combine(source, DataFolder, Path.GetFileName(file))) == false)
                {
                    stale.Add(file);
                }
            }

            return stale;
        }

        private bool SameContent(string first, string second)
        {
            byte[] left = File.ReadAllBytes(first);
            byte[] right = File.ReadAllBytes(second);

            if (left.Length != right.Length)
            {
                return false;
            }

            for (int index = 0; index < left.Length; index++)
            {
                if (left[index] != right[index])
                {
                    return false;
                }
            }

            return true;
        }

        private string RelativePath(string source, string file)
        {
            return file.Substring(source.Length).TrimStart('/', '\\');
        }

        private void Copy(string source, string destination)
        {
            Directory.CreateDirectory(destination);

            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(MetaExtension, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string target = Path.Combine(destination, RelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
            }
        }
    }
}
