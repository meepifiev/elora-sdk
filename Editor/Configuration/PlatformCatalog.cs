using System.Collections.Generic;
using Elora.SDK.Mobile;
using Elora.SDK.Portals;
using Elora.SDK.Providers;
using Elora.SDK.YandexGames;
using Elora.SDK.YouTubePlayables;
using UnityEditor;

namespace Elora.SDK.Editor.Configuration
{
    public class PlatformCatalog
    {
        private const string Platforms = "Packages/com.elora.sdk/Runtime/Platforms/";
        private const string Portals = Platforms + "Portals/Plugins/WebGL/elorasdk.";
        private const string BridgeExtension = ".jspre";

        private readonly List<PlatformDescriptor> _all;

        public PlatformCatalog()
        {
            _all = new List<PlatformDescriptor>
            {
                new PlatformDescriptor(PlatformId.YandexGames, "Yandex Games", "ELORASDK_YANDEX_GAMES", Platforms + "YandexGames/Plugins/WebGL/elorasdk.yandex.jspre", Yandex)
                {
                    Head = "<script src=\"/sdk.js\"></script>",
                    Compression = WebCompression.Brotli,
                    DecompressionFallback = false
                },
                new PlatformDescriptor(PlatformId.YouTubePlayables, "YouTube Playables", "ELORASDK_YOUTUBE_PLAYABLES", Platforms + "YouTubePlayables/Plugins/WebGL/elorasdk.youtube.jspre", YouTube)
                {
                    Head = "<script src=\"https://www.youtube.com/game_api/v1\"></script>",
                    Compression = WebCompression.Disabled,
                    DecompressionFallback = false
                },
                new PlatformDescriptor(PlatformId.CrazyGames, "CrazyGames", "ELORASDK_CRAZY_GAMES", Portal(PlatformId.CrazyGames), configuration => Portal(configuration, new CrazyGamesPlatformProvider(), true, false, false))
                {
                    Head = Script("https://sdk.crazygames.com/crazygames-sdk-v3.js"),
                    Compression = WebCompression.Brotli,
                    DecompressionFallback = false,
                    NameFilesAsHashes = true
                },
                new PlatformDescriptor(PlatformId.Poki, "Poki", "ELORASDK_POKI", Portal(PlatformId.Poki), configuration => Portal(configuration, new PokiPlatformProvider(), false, false, false))
                {
                    Head = Script("https://game-cdn.poki.com/scripts/v2/poki-sdk.js"),
                    Compression = WebCompression.Disabled,
                    DecompressionFallback = false,
                    NameFilesAsHashes = true
                },
                new PlatformDescriptor(PlatformId.GameDistribution, "GameDistribution", "ELORASDK_GAME_DISTRIBUTION", Portal(PlatformId.GameDistribution), configuration => Portal(configuration, new GameDistributionPlatformProvider(), false, false, false)),
                new PlatformDescriptor(PlatformId.Y8, "Y8", "ELORASDK_Y8", Portal(PlatformId.Y8), configuration => Portal(configuration, new Y8PlatformProvider(), true, true, false))
                {
                    Head = Script("https://cdn.y8.com/minimal-sdk/2-0/y8.min.js")
                },
                new PlatformDescriptor(PlatformId.Lagged, "Lagged", "ELORASDK_LAGGED", Portal(PlatformId.Lagged), configuration => Portal(configuration, new LaggedPlatformProvider(), true, true, false))
                {
                    Head = Script("https://lagged.com/api/rev-share/lagged.js")
                },
                new PlatformDescriptor(PlatformId.Msn, "MSN", "ELORASDK_MSN", Portal(PlatformId.Msn), configuration => Portal(configuration, new MsnPlatformProvider(), true, true, true))
                {
                    Head = Script("https://assets.msn.com/staticsb/statics/latest/msstart-games-sdk/msstart-v1.0.0-rc.23.min.js")
                },
                new PlatformDescriptor(PlatformId.Xiaomi, "Xiaomi", "ELORASDK_XIAOMI", Portal(PlatformId.Xiaomi), configuration => Portal(configuration, new XiaomiPlatformProvider(), false, false, false)),
                new PlatformDescriptor(PlatformId.Facebook, "Facebook", "ELORASDK_FACEBOOK", Portal(PlatformId.Facebook), configuration => Portal(configuration, new FacebookPlatformProvider(), true, true, true))
                {
                    Head = "<script src=\"https://connect.facebook.net/en_US/fbinstant.8.0.js\"></script>",
                    Compression = WebCompression.Disabled,
                    DecompressionFallback = false
                },
                new PlatformDescriptor(PlatformId.Playgama, "Playgama", "ELORASDK_PLAYGAMA", Portal(PlatformId.Playgama), Playgama)
                {
                    Head = "<script src=\"https://bridge.playgama.com/v2/stable/playgama-bridge.js\"></script>",
                    Compression = WebCompression.Brotli
                },
                new PlatformDescriptor(PlatformId.RuStore, "RuStore", "ELORASDK_RUSTORE", "", RuStore)
                {
                    Target = BuildTarget.Android
                },
                new PlatformDescriptor(PlatformId.Telegram, "Telegram", "ELORASDK_TELEGRAM", Portal(PlatformId.Telegram), Telegram)
                {
                    Head = Script("https://telegram.org/js/telegram-web-app.js")
                },
                new PlatformDescriptor(PlatformId.EloraGames, "Elora Games", "ELORASDK_ELORA_GAMES", Portal(PlatformId.EloraGames), configuration => Portal(configuration, new EloraGamesPlatformProvider(), true, true, true))
                {
                    Compression = WebCompression.Brotli,
                    DecompressionFallback = false,
                    NameFilesAsHashes = true
                }
            };
        }

        public IReadOnlyList<PlatformDescriptor> All => _all;

        public PlatformDescriptor Find(PlatformId platform)
        {
            foreach (PlatformDescriptor descriptor in _all)
            {
                if (descriptor.Platform == platform)
                {
                    return descriptor;
                }
            }

            return null;
        }

        public BuildTarget TargetOf(PlatformId platform)
        {
            PlatformDescriptor descriptor = Find(platform);
            return descriptor == null ? BuildTarget.WebGL : descriptor.Target;
        }

        private string Portal(PlatformId platform)
        {
            return Portals + new PlatformKeys().Of(platform) + BridgeExtension;
        }

        private string Script(string url)
        {
            return "<script src=\"" + url + "\" async onerror=\"this.setAttribute('data-failed','1')\"></script>";
        }

        private void Yandex(SdkConfiguration configuration)
        {
            configuration.PlatformProvider = new YandexGamesPlatformProvider();
            configuration.Ads = new YandexGamesAdsProvider();
            configuration.Data = new YandexGamesDataProvider();
            configuration.Payments = new YandexGamesPaymentsProvider();
            configuration.LanguageProvider = new YandexGamesLanguageProvider();
            configuration.Player = new YandexGamesPlayerProvider();
            configuration.Leaderboards = new YandexGamesLeaderboardsProvider();
            configuration.Flags = new YandexGamesFlagsProvider();
            configuration.TimeProvider = new YandexGamesTimeProvider();
            configuration.GameEvents = new YandexGamesGameEventsProvider();
            configuration.Review = new YandexGamesReviewProvider();
            configuration.GameLabel = new YandexGamesGameLabelProvider();
            configuration.Links = new YandexGamesLinksProvider();
        }

        private void YouTube(SdkConfiguration configuration)
        {
            configuration.PlatformProvider = new YouTubePlayablesPlatformProvider();
            configuration.Ads = new YouTubePlayablesAdsProvider();
            configuration.Data = new YouTubePlayablesDataProvider();
            configuration.LanguageProvider = new YouTubePlayablesLanguageProvider();
            configuration.Leaderboards = new YouTubePlayablesLeaderboardsProvider();
            configuration.GameEvents = new YouTubePlayablesGameEventsProvider();
            configuration.PauseOnFocusLoss = false;
        }

        private void RuStore(SdkConfiguration configuration)
        {
            configuration.PlatformProvider = new RuStorePlatformProvider();
            configuration.Data = new LocalDataProvider();
            configuration.LanguageProvider = new DeviceLanguageProvider();
        }

        private void Telegram(SdkConfiguration configuration)
        {
            Portal(configuration, new TelegramPlatformProvider(), true, false, false);
            configuration.Data = new TelegramDataProvider();
        }

        private void Playgama(SdkConfiguration configuration)
        {
            Portal(configuration, new PlaygamaPlatformProvider(), true, true, true);
            configuration.Ads = new PortalAdsProvider { MinimumInterstitialIntervalSeconds = 0 };
        }

        private void Portal(SdkConfiguration configuration, IPlatformProvider platform, bool player, bool leaderboards, bool payments)
        {
            configuration.PlatformProvider = platform;
            configuration.Ads = new PortalAdsProvider();
            configuration.Data = new PortalDataProvider();
            configuration.LanguageProvider = new PortalLanguageProvider();
            configuration.GameEvents = new PortalGameEventsProvider();

            if (player)
            {
                configuration.Player = new PortalPlayerProvider();
            }

            if (leaderboards)
            {
                configuration.Leaderboards = new PortalLeaderboardsProvider();
            }

            if (payments)
            {
                configuration.Payments = new PortalPaymentsProvider();
            }
        }
    }
}
