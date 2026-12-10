using System.Collections.Generic;
using System.IO;
using Elora.SDK.Services.Json;

namespace Elora.SDK.Editor.Build
{
    public class PlatformBuildFiles
    {
        public const string FacebookConfigurationFile = "fbapp-config.json";
        public const string PlaygamaConfigurationFile = "playgama-bridge-config.json";

        private readonly JsonWriter _json = new JsonWriter();

        public void Write(EloraSDKSettings settings, string folder)
        {
            SdkConfiguration configuration = settings == null ? null : settings.ActiveConfiguration;

            if (configuration == null)
            {
                return;
            }

            switch (configuration.Platform)
            {
                case PlatformId.Facebook:
                    WriteMissing(folder, FacebookConfigurationFile, Facebook());
                    break;

                case PlatformId.Playgama:
                    WriteMissing(folder, PlaygamaConfigurationFile, Playgama(settings));
                    break;
            }
        }

        public Dictionary<string, object> Facebook()
        {
            return new Dictionary<string, object>
            {
                {
                    "instant_games", new Dictionary<string, object>
                    {
                        { "platform_version", "RICH_GAMEPLAY" },
                        { "navigation_menu_version", "NAV_FLOATING" }
                    }
                }
            };
        }

        public Dictionary<string, object> Playgama(EloraSDKSettings settings)
        {
            List<object> payments = new List<object>();
            List<object> leaderboards = new List<object>();

            foreach (ProductDefinition product in settings.Products)
            {
                payments.Add(new Dictionary<string, object> { { "id", product.PlatformIdFor(PlatformId.Playgama) } });
            }

            foreach (LeaderboardDefinition leaderboard in settings.Leaderboards)
            {
                leaderboards.Add(new Dictionary<string, object> { { "id", leaderboard.PlatformIdFor(PlatformId.Playgama) } });
            }

            return new Dictionary<string, object> { { "payments", payments }, { "leaderboards", leaderboards } };
        }

        private void WriteMissing(string folder, string name, Dictionary<string, object> content)
        {
            string path = Path.Combine(folder, name);

            if (Directory.Exists(folder) && File.Exists(path) == false)
            {
                File.WriteAllText(path, _json.Write(content));
            }
        }
    }
}
