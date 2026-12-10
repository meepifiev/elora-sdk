using System;
using System.Collections.Generic;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    public abstract class PortalPlatformProvider : BridgeProviderBase, IPlatformProvider, IRequiredSettings
    {
        private readonly LanguageCodes _codes = new LanguageCodes();
        private string _languageCode = "";

        public event Action<bool> PauseRequested;
        public event Action<bool> PlatformMuteChanged;

        public abstract PlatformId Platform { get; }
        public string AppId { get; private set; } = "";
        public DeviceType DeviceType { get; private set; } = DeviceType.Desktop;
        public bool SupportsPlatformMute { get; private set; }
        public bool IsPlatformMuted { get; private set; }

        public virtual IReadOnlyList<string> MissingSettings => Array.Empty<string>();

        public override void Attach(WebBridge bridge)
        {
            base.Attach(bridge);
            bridge.EventReceived += OnBridgeEvent;
        }

        public void Initialize(Action<ProviderState> onInitialized)
        {
            BridgePayload settings = new BridgePayload();
            WriteSettings(settings);

            InitializeWith("platform", "initialize", settings, onInitialized, response =>
            {
                AppId = response.GetString("appId");
                _languageCode = response.GetString("language");
                SupportsPlatformMute = response.GetBool("mute");
                IsPlatformMuted = response.GetBool("muted");
                DeviceType = response.GetString("deviceType") == "mobile" ? DeviceType.Mobile : response.GetString("deviceType") == "tablet" ? DeviceType.Tablet : DeviceType.Desktop;

                if (SupportsPlatformMute)
                {
                    PlatformMuteChanged?.Invoke(IsPlatformMuted);
                }
            });
        }

        public void ShowContinuePrompt(Action onContinue)
        {
            string languageCode = _codes.TryParse(_languageCode, out Language language) ? _codes.ToCode(language) : "en";
            Call("platform", "continuePrompt", new BridgePayload().Set("language", languageCode), _ => onContinue?.Invoke());
        }

        protected virtual void WriteSettings(BridgePayload settings)
        {
        }

        protected IReadOnlyList<string> Missing(params string[] pairs)
        {
            List<string> missing = new List<string>();

            for (int index = 0; index + 1 < pairs.Length; index += 2)
            {
                if (string.IsNullOrWhiteSpace(pairs[index + 1]))
                {
                    missing.Add(pairs[index]);
                }
            }

            return missing;
        }

        private void OnBridgeEvent(BridgeEventCode code, BridgeResponse response)
        {
            switch (code)
            {
                case BridgeEventCode.Pause:
                    PauseRequested?.Invoke(true);
                    break;

                case BridgeEventCode.Resume:
                    PauseRequested?.Invoke(false);
                    break;

                case BridgeEventCode.MuteChanged:
                    IsPlatformMuted = response.GetBool("muted");
                    PlatformMuteChanged?.Invoke(IsPlatformMuted);
                    break;
            }
        }
    }
}
