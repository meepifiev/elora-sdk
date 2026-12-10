using System;
using System.Collections.Generic;
using UnityEngine;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.GameDistribution)]
    public class GameDistributionPlatformProvider : PortalPlatformProvider
    {
        [SerializeField] private string _gameId = "";

        public override PlatformId Platform => PlatformId.GameDistribution;
        public override IReadOnlyList<string> MissingSettings => Missing("Game ID", _gameId);

        protected override void WriteSettings(BridgePayload settings)
        {
            settings.Set("gameId", _gameId);
        }
    }
}
