using System;
using System.Collections.Generic;
using UnityEngine;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.Y8)]
    public class Y8PlatformProvider : PortalPlatformProvider
    {
        [SerializeField] private string _appId = "";
        [SerializeField] private string _gameId = "";

        public override PlatformId Platform => PlatformId.Y8;
        public override IReadOnlyList<string> MissingSettings => Missing("App ID", _appId, "Game ID", _gameId);

        protected override void WriteSettings(BridgePayload settings)
        {
            settings.Set("appId", _appId).Set("gameId", _gameId);
        }
    }
}
