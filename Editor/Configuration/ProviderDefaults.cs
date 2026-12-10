using Elora.SDK.Providers;

namespace Elora.SDK.Editor.Configuration
{
    public class ProviderDefaults
    {
        private readonly PlatformCatalog _catalog = new PlatformCatalog();

        public void Apply(SdkConfiguration configuration, PlatformId platform)
        {
            configuration.PlatformProvider = new FallbackPlatformProvider();
            configuration.Ads = new UnsupportedAdsProvider();
            configuration.Data = new UnsupportedDataProvider();
            configuration.Payments = new UnsupportedPaymentsProvider();
            configuration.LanguageProvider = new FallbackLanguageProvider();
            configuration.Player = new UnsupportedPlayerProvider();
            configuration.Leaderboards = new UnsupportedLeaderboardsProvider();
            configuration.Flags = new UnsupportedFlagsProvider();
            configuration.TimeProvider = new FallbackTimeProvider();
            configuration.GameEvents = new FallbackGameEventsProvider();
            configuration.Review = new UnsupportedReviewProvider();
            configuration.GameLabel = new UnsupportedGameLabelProvider();
            configuration.Links = new UnsupportedLinksProvider();
            configuration.DefineSymbol = "";
            _catalog.Find(platform)?.ApplyProviders(configuration);
        }
    }
}
