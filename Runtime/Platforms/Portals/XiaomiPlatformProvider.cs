using System;
using System.Collections.Generic;
using UnityEngine;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.Xiaomi)]
    public class XiaomiPlatformProvider : PortalPlatformProvider
    {
        [SerializeField] private string _adSenseId = "";
        [SerializeField] private bool _testMode;

        public override PlatformId Platform => PlatformId.Xiaomi;
        public override IReadOnlyList<string> MissingSettings => Missing("AdSense ID", _adSenseId);

        protected override void WriteSettings(BridgePayload settings)
        {
            settings.Set("adSenseId", _adSenseId).Set("testMode", _testMode);
        }
    }
}
