using System;
using UnityEditor;

namespace Elora.SDK.Editor.Configuration
{
    public class PlatformDescriptor
    {
        private readonly Action<SdkConfiguration> _providers;

        public PlatformDescriptor(PlatformId platform, string name, string defineSymbol, string bridgePath, Action<SdkConfiguration> providers)
        {
            Platform = platform;
            Key = new PlatformKeys().Of(platform);
            Name = name;
            DefineSymbol = defineSymbol;
            BridgePath = bridgePath;
            _providers = providers;
        }

        public PlatformId Platform { get; }
        public string Key { get; }
        public string Name { get; }
        public string DefineSymbol { get; }
        public string BridgePath { get; }
        public string DescriptionKey => "platform." + Key + "Description";
        public BuildTarget Target { get; internal set; } = BuildTarget.WebGL;
        public bool IsWeb => Target == BuildTarget.WebGL;
        public string Head { get; internal set; } = "";
        public WebCompression Compression { get; internal set; } = WebCompression.Gzip;
        public bool DecompressionFallback { get; internal set; } = true;
        public bool NameFilesAsHashes { get; internal set; }

        public void ApplyProviders(SdkConfiguration configuration)
        {
            _providers(configuration);
            configuration.DefineSymbol = DefineSymbol;
        }
    }
}
