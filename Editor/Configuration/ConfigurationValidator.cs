using System.Collections.Generic;
using Elora.SDK.Portals;
using Elora.SDK.Providers;

namespace Elora.SDK.Editor.Configuration
{
    public class ConfigurationValidator
    {
        private readonly ProviderPlatformRules _platformRules = new ProviderPlatformRules();

        public IReadOnlyList<ConfigurationIssue> Validate(SdkConfiguration configuration)
        {
            List<ConfigurationIssue> issues = new List<ConfigurationIssue>();

            if (configuration == null)
            {
                issues.Add(new ConfigurationIssue("issue.noConfiguration"));
                return issues;
            }

            if (configuration.Platform == PlatformId.YouTubePlayables && configuration.PlayerSettings.ApplyCompression && configuration.PlayerSettings.Compression != WebCompression.Disabled)
            {
                issues.Add(new ConfigurationIssue("issue.youtubeCompression"));
            }

            if (configuration.Platform == PlatformId.YouTubePlayables && configuration.PauseOnFocusLoss)
            {
                issues.Add(new ConfigurationIssue("issue.youtubeFocusPause"));
            }

            if (configuration.PlatformProvider == null)
            {
                issues.Add(new ConfigurationIssue("issue.noPlatformProvider"));
            }

            foreach (IProvider provider in Providers(configuration))
            {
                if (provider is IRequiredSettings required)
                {
                    foreach (string setting in required.MissingSettings)
                    {
                        issues.Add(new ConfigurationIssue("issue.settingMissing", setting));
                    }
                }
            }

            if (configuration.Platform == PlatformId.Playgama && configuration.Ads is PortalAdsProvider ads && ads.MinimumInterstitialIntervalSeconds > 0)
            {
                issues.Add(new ConfigurationIssue("issue.playgamaInterval"));
            }

            foreach (IProvider provider in Providers(configuration))
            {
                if (provider != null && _platformRules.IsAvailable(provider.GetType(), configuration.Platform) == false)
                {
                    issues.Add(new ConfigurationIssue("issue.providerUnavailable", provider.GetType().Name, configuration.Platform));
                }
            }

            return issues;
        }

        private IEnumerable<IProvider> Providers(SdkConfiguration configuration)
        {
            yield return configuration.PlatformProvider;
            yield return configuration.Ads;
            yield return configuration.Data;
            yield return configuration.Payments;
            yield return configuration.LanguageProvider;
            yield return configuration.Player;
            yield return configuration.Leaderboards;
            yield return configuration.Flags;
            yield return configuration.TimeProvider;
            yield return configuration.GameEvents;
            yield return configuration.Review;
            yield return configuration.GameLabel;
        }
    }
}
