using System;
using System.Collections.Generic;
using UnityEngine;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.Lagged)]
    public class LaggedPlatformProvider : PortalPlatformProvider
    {
        [SerializeField] private string _developerId = "";
        [SerializeField] private string _publisherId = "";

        public override PlatformId Platform => PlatformId.Lagged;
        public override IReadOnlyList<string> MissingSettings => Missing("Dev ID", _developerId, "Publisher ID", _publisherId);

        protected override void WriteSettings(BridgePayload settings)
        {
            settings.Set("developerId", _developerId).Set("publisherId", _publisherId);
        }
    }
}
