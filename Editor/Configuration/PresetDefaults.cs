namespace Elora.SDK.Editor.Configuration
{
    public class PresetDefaults
    {
        private readonly PlatformCatalog _catalog = new PlatformCatalog();

        public void Apply(PlayerSettingsPreset preset, PlatformId platform)
        {
            preset.Template = PlayerSettingsPreset.DefaultTemplate;
            preset.DataCaching = true;
            preset.RunInBackground = true;
            preset.MemorySizeMegabytes = 512;
            preset.DebugSymbols = DebugSymbolMode.Off;
            preset.Exceptions = ExceptionSupport.ExplicitlyThrownExceptionsOnly;

            PlatformDescriptor descriptor = _catalog.Find(platform);
            preset.Compression = descriptor == null ? WebCompression.Brotli : descriptor.Compression;
            preset.DecompressionFallback = descriptor != null && descriptor.DecompressionFallback;
            preset.NameFilesAsHashes = descriptor != null && descriptor.NameFilesAsHashes;
            preset.ApplyNameFilesAsHashes = preset.NameFilesAsHashes;
            preset.Stripping = platform == PlatformId.YouTubePlayables ? StrippingLevel.High : StrippingLevel.Medium;
        }
    }
}
