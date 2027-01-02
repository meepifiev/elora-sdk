#if UNITY_EDITOR
using System;
using Elora.SDK.Providers;

namespace Elora.SDK.Simulation
{
    public class SimulationFactory
    {
        private readonly PlatformId _platform;
        private readonly SimulationSettings _simulation = new SimulationSettings();
        private readonly EloraSDKSettings _settings;

        public SimulationFactory(PlatformId platform, EloraSDKSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));

            _platform = platform;
            _simulation.Load();
        }

        public IPlatformProvider Platform(IPlatformProvider configured)
        {
            return new SimulationPlatformProvider(_platform, configured.SupportsPlatformMute, _simulation);
        }

        public IAdsProvider Ads(IAdsProvider configured)
        {
            if (configured is UnsupportedAdsProvider)
            {
                return configured;
            }

            return new SimulationAdsProvider(configured.SupportsInterstitial, configured.SupportsRewarded, configured.SupportsBanner, _platform, _simulation);
        }

        public IDataProvider Data(IDataProvider configured)
        {
            if (configured is UnsupportedDataProvider)
            {
                return new SimulationDataProvider(0, 0, _simulation);
            }

            return new SimulationDataProvider(configured.MaximumBytes, configured.RecommendedBytes, _simulation);
        }

        public IPaymentsProvider Payments(IPaymentsProvider configured)
        {
            if (configured is UnsupportedPaymentsProvider)
            {
                return configured;
            }

            return new SimulationPaymentsProvider(_platform, _simulation);
        }

        public ILanguageProvider Language(ILanguageProvider configured)
        {
            return new SimulationLanguageProvider(_settings, _simulation);
        }

        public IPlayerProvider Player(IPlayerProvider configured)
        {
            if (configured is UnsupportedPlayerProvider)
            {
                return configured;
            }

            return new SimulationPlayerProvider(_simulation);
        }

        public ILeaderboardsProvider Leaderboards(ILeaderboardsProvider configured)
        {
            if (configured is UnsupportedLeaderboardsProvider)
            {
                return configured;
            }

            return new SimulationLeaderboardsProvider(configured.SupportsLoad, _simulation);
        }

        public IFlagsProvider Flags(IFlagsProvider configured)
        {
            if (configured is UnsupportedFlagsProvider)
            {
                return configured;
            }

            return new SimulationFlagsProvider(_simulation);
        }

        public ITimeProvider Time(ITimeProvider configured)
        {
            return new SimulationTimeProvider(configured.IsServerTime);
        }

        public IGameEventsProvider GameEvents(IGameEventsProvider configured)
        {
            return new SimulationGameEventsProvider();
        }

        public IReviewProvider Review(IReviewProvider configured)
        {
            if (configured is UnsupportedReviewProvider)
            {
                return configured;
            }

            return new SimulationReviewProvider();
        }

        public IGameLabelProvider GameLabel(IGameLabelProvider configured)
        {
            if (configured is UnsupportedGameLabelProvider)
            {
                return configured;
            }

            return new SimulationGameLabelProvider();
        }

        public ILinksProvider Links(ILinksProvider configured)
        {
            if (configured is UnsupportedLinksProvider)
            {
                return configured;
            }

            return new SimulationLinksProvider(configured);
        }
    }
}
#endif
