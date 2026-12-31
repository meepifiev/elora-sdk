using System;
using System.Collections.Generic;
using Elora.SDK.Editor.Build;
using Elora.SDK.Editor.Configuration;
using Elora.SDK.Editor.Toolkit.Localization;
using Elora.SDK.Portals;
using Elora.SDK.Providers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Elora.SDK.Tests.Build
{
    public class PlatformCatalogTests
    {
        private readonly PlatformCatalog _catalog = new PlatformCatalog();

        [Test]
        public void EveryPlatformIsDescribedOnce()
        {
            HashSet<string> keys = new HashSet<string>();
            HashSet<string> defines = new HashSet<string>();

            foreach (PlatformId platform in Enum.GetValues(typeof(PlatformId)))
            {
                if (platform == PlatformId.Editor)
                {
                    Assert.IsNull(_catalog.Find(platform));
                    continue;
                }

                PlatformDescriptor descriptor = _catalog.Find(platform);
                Assert.IsNotNull(descriptor, platform.ToString());
                Assert.IsTrue(keys.Add(descriptor.Key), descriptor.Key);
                Assert.IsTrue(defines.Add(descriptor.DefineSymbol), descriptor.DefineSymbol);
            }

            Assert.AreEqual(keys.Count, _catalog.All.Count);
        }

        [Test]
        public void EveryPlatformHasLocalizedDescription()
        {
            ToolkitLocalization localization = new ToolkitLocalization();

            foreach (PlatformDescriptor descriptor in _catalog.All)
            {
                Assert.IsTrue(localization.Contains(descriptor.DescriptionKey), descriptor.DescriptionKey);
            }
        }

        [Test]
        public void DefaultProvidersBelongToThePlatform()
        {
            ProviderPlatformRules rules = new ProviderPlatformRules();
            ProviderDefaults defaults = new ProviderDefaults();

            foreach (PlatformDescriptor descriptor in _catalog.All)
            {
                SdkConfiguration configuration = ScriptableObject.CreateInstance<SdkConfiguration>();

                try
                {
                    defaults.Apply(configuration, descriptor.Platform);
                    IProvider[] providers = { configuration.PlatformProvider, configuration.Ads, configuration.Data, configuration.Payments, configuration.LanguageProvider, configuration.Player, configuration.Leaderboards, configuration.GameEvents };

                    foreach (IProvider provider in providers)
                    {
                        Assert.IsNotNull(provider, descriptor.Name);
                        Assert.IsTrue(rules.IsAvailable(provider.GetType(), descriptor.Platform), descriptor.Name + ": " + provider.GetType().Name);
                    }

                    Assert.AreEqual(descriptor.Platform, configuration.PlatformProvider.Platform);
                    Assert.AreEqual(descriptor.DefineSymbol, configuration.DefineSymbol);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(configuration);
                }
            }
        }

        [Test]
        public void RequiredPlatformSettingsAreReported()
        {
            SdkConfiguration configuration = ScriptableObject.CreateInstance<SdkConfiguration>();

            try
            {
                configuration.Platform = PlatformId.GameDistribution;
                new ProviderDefaults().Apply(configuration, PlatformId.GameDistribution);
                IReadOnlyList<ConfigurationIssue> issues = new ConfigurationValidator().Validate(configuration);

                Assert.AreEqual(1, issues.Count);
                Assert.AreEqual("issue.settingMissing", issues[0].Key);
                CollectionAssert.IsEmpty(new CrazyGamesPlatformProvider().MissingSettings);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(configuration);
            }
        }

        [Test]
        public void PlaygamaLeavesAdPacingAndStartupToTheBridge()
        {
            SdkConfiguration configuration = ScriptableObject.CreateInstance<SdkConfiguration>();

            try
            {
                configuration.Platform = PlatformId.Playgama;
                new ProviderDefaults().Apply(configuration, PlatformId.Playgama);
                PortalAdsProvider ads = (PortalAdsProvider)configuration.Ads;
                string head = new PlatformCatalog().Find(PlatformId.Playgama).Head;

                Assert.AreEqual(0, ads.MinimumInterstitialIntervalSeconds);
                CollectionAssert.IsEmpty(new ConfigurationValidator().Validate(configuration));
                StringAssert.DoesNotContain("async", head);

                ads.MinimumInterstitialIntervalSeconds = 30;
                IReadOnlyList<ConfigurationIssue> issues = new ConfigurationValidator().Validate(configuration);

                Assert.AreEqual(1, issues.Count);
                Assert.AreEqual("issue.playgamaInterval", issues[0].Key);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(configuration);
            }
        }

        [Test]
        public void EloraGamesNeedsNoSettingsAndNoOutsideScripts()
        {
            SdkConfiguration configuration = ScriptableObject.CreateInstance<SdkConfiguration>();

            try
            {
                configuration.Platform = PlatformId.EloraGames;
                new ProviderDefaults().Apply(configuration, PlatformId.EloraGames);
                PlatformDescriptor descriptor = _catalog.Find(PlatformId.EloraGames);

                Assert.IsInstanceOf<EloraGamesPlatformProvider>(configuration.PlatformProvider);
                Assert.IsInstanceOf<PortalDataProvider>(configuration.Data);
                Assert.IsInstanceOf<PortalPlayerProvider>(configuration.Player);
                Assert.IsInstanceOf<PortalPaymentsProvider>(configuration.Payments);
                Assert.IsInstanceOf<PortalLeaderboardsProvider>(configuration.Leaderboards);
                Assert.AreEqual("eloragames", descriptor.Key);
                Assert.IsEmpty(descriptor.Head);
                Assert.IsTrue(new ToolkitLocalization().Contains(descriptor.DescriptionKey));
                CollectionAssert.IsEmpty(new ConfigurationValidator().Validate(configuration));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(configuration);
            }
        }

        [Test]
        public void TelegramKeepsSavesInItsCloudAndAsksForNothing()
        {
            SdkConfiguration configuration = ScriptableObject.CreateInstance<SdkConfiguration>();

            try
            {
                configuration.Platform = PlatformId.Telegram;
                new ProviderDefaults().Apply(configuration, PlatformId.Telegram);
                PlatformDescriptor descriptor = _catalog.Find(PlatformId.Telegram);

                Assert.IsInstanceOf<TelegramPlatformProvider>(configuration.PlatformProvider);
                Assert.IsInstanceOf<TelegramDataProvider>(configuration.Data);
                Assert.IsInstanceOf<PortalAdsProvider>(configuration.Ads);
                Assert.IsInstanceOf<PortalPlayerProvider>(configuration.Player);
                Assert.Less(configuration.Data.MaximumBytes, new PortalDataProvider().MaximumBytes);
                Assert.IsTrue(descriptor.IsWeb);
                StringAssert.Contains("telegram-web-app.js", descriptor.Head);
                CollectionAssert.IsEmpty(new ConfigurationValidator().Validate(configuration));
                Assert.IsFalse(new ProviderPlatformRules().IsAvailable(typeof(PortalDataProvider), PlatformId.Telegram));

                ToolkitLocalization localization = new ToolkitLocalization();
                SerializedProperty field = new SerializedObject(configuration).FindProperty("_platformProvider");
                Assert.IsNotNull(field);

                foreach (string name in new[] { "interstitialBlockId", "rewardedBlockId", "tmadsAppKey", "tmadsFirst" })
                {
                    Assert.IsNotNull(field.FindPropertyRelative("_" + name), name);
                    Assert.IsTrue(localization.Contains("provider.field." + name), name);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(configuration);
            }
        }

        [Test]
        public void PortalsAskingForHashedNamesGetThem()
        {
            PlayerSettingsPreset crazyGames = new PlayerSettingsPreset();
            PlayerSettingsPreset facebook = new PlayerSettingsPreset();
            new PresetDefaults().Apply(crazyGames, PlatformId.CrazyGames);
            new PresetDefaults().Apply(facebook, PlatformId.Facebook);

            Assert.IsTrue(crazyGames.ApplyNameFilesAsHashes);
            Assert.IsTrue(crazyGames.NameFilesAsHashes);
            Assert.IsFalse(facebook.ApplyNameFilesAsHashes);
            Assert.AreEqual(WebCompression.Disabled, facebook.Compression);
        }

        [Test]
        public void PlaygamaConfigurationFileListsProjectIds()
        {
            EloraSDKSettings settings = ScriptableObject.CreateInstance<EloraSDKSettings>();

            try
            {
                settings.Products.Add(new ProductDefinition("coins", ProductType.Consumable));
                Dictionary<string, object> config = new PlatformBuildFiles().Playgama(settings);
                List<object> payments = (List<object>)config["payments"];

                Assert.AreEqual(1, payments.Count);
                Assert.AreEqual("coins", ((Dictionary<string, object>)payments[0])["id"]);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }
    }
}
