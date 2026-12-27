using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Portals
{
    [Serializable]
    [ProviderPlatforms(PlatformId.Telegram)]
    public class TelegramDataProvider : PortalDataProvider
    {
        private const int CloudLimitBytes = 200 * 1024;
        private const int CloudRecommendedBytes = 32 * 1024;

        public override int MaximumBytes => CloudLimitBytes;
        public override int RecommendedBytes => CloudRecommendedBytes;
    }
}
