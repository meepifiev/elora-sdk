using System;
using UnityEngine;
using Elora.SDK.Bridge;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.Telegram)]
    public class TelegramPlatformProvider : PortalPlatformProvider
    {
        [SerializeField] private string _interstitialBlockId = "";
        [SerializeField] private string _rewardedBlockId = "";
        [SerializeField] private string _tmadsAppKey = "";
        [SerializeField] private bool _tmadsFirst;

        public override PlatformId Platform => PlatformId.Telegram;

        protected override void WriteSettings(BridgePayload settings)
        {
            settings.Set("interstitialBlockId", _interstitialBlockId.Trim()).Set("rewardedBlockId", _rewardedBlockId.Trim());
            settings.Set("tmadsAppKey", _tmadsAppKey.Trim()).Set("tmadsFirst", _tmadsFirst);
        }
    }
}
