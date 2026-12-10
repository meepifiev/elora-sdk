using System.Collections.Generic;
using Elora.SDK.Editor.Configuration;
using Elora.SDK.Editor.Updates;
using Elora.SDK.Providers;
using NUnit.Framework;

namespace Elora.SDK.Tests.Build
{
    public class ModuleCatalogTests
    {
        private const string Catalog = "{\"modules\":[{\"id\":\"example\",\"name\":\"Example\",\"package\":\"com.elora.sdk.example\",\"repository\":\"meepifiev/EloraSDK\",\"path\":\"Modules/com.elora.sdk.example\",\"requires\":\"0.1.0\",\"platforms\":[\"YandexGames\"]},{\"name\":\"No package\"}]}";

        private readonly ModuleCatalog _catalog = new ModuleCatalog();

        [Test]
        public void ModulesWithPackageAreParsed()
        {
            ModuleCatalogResult result = _catalog.Parse(Catalog);

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(1, result.Modules.Count);
            Assert.AreEqual("com.elora.sdk.example", result.Modules[0].Package);
            CollectionAssert.AreEqual(new[] { "YandexGames" }, result.Modules[0].Platforms);
        }

        [Test]
        public void GitUrlIncludesPathAndTag()
        {
            ModuleDefinition module = _catalog.Parse(Catalog).Modules[0];

            Assert.AreEqual("https://github.com/meepifiev/EloraSDK.git?path=Modules/com.elora.sdk.example#v1.0.0", _catalog.GitUrl(module, "v1.0.0"));
            Assert.AreEqual("https://github.com/meepifiev/EloraSDK.git?path=Modules/com.elora.sdk.example", _catalog.GitUrl(module, ""));
        }

        [Test]
        public void CatalogComesFromTheRawFileWithoutTheApi()
        {
            StringAssert.StartsWith("https://raw.githubusercontent.com/", ModuleCatalog.CatalogUrl);
        }

        [Test]
        public void FailedRequestFallsBackToTheShippedFile()
        {
            ModuleCatalogResult result = _catalog.Local("HTTP/1.1 403 Forbidden");

            Assert.IsTrue(result.IsSuccess);
            Assert.Greater(result.Modules.Count, 0);
        }

        [Test]
        public void HighestTagIsReadFromTheAtomFeed()
        {
            string feed = "<feed><title>Tags</title><entry><title>v1.2.0</title></entry><entry><title>v1.10.1</title></entry><entry><title>v1.9.0</title></entry></feed>";

            Assert.AreEqual("1.10.1", new ModuleUpdates().Highest(feed));
        }

        [Test]
        public void EmptyFeedHasNoVersion()
        {
            Assert.AreEqual("", new ModuleUpdates().Highest("<feed><title>Tags</title></feed>"));
        }

        [Test]
        public void ShippedCatalogListsEveryModule()
        {
            ModuleCatalogResult result = _catalog.Local("");
            List<string> packages = new List<string>();

            foreach (ModuleDefinition module in result.Modules)
            {
                packages.Add(module.Package);
            }

            CollectionAssert.Contains(packages, "com.elora.sdk.analytics");
        }

        [Test]
        public void CatalogWithoutModulesListFails()
        {
            Assert.IsFalse(_catalog.Parse("{}").IsSuccess);
        }

        [Test]
        public void PlatformAttributeLimitsProviders()
        {
            ProviderPlatformRules rules = new ProviderPlatformRules();

            Assert.IsTrue(rules.IsAvailable(typeof(YandexGames.YandexGamesAdsProvider), PlatformId.YandexGames));
            Assert.IsFalse(rules.IsAvailable(typeof(YandexGames.YandexGamesAdsProvider), PlatformId.YouTubePlayables));
            Assert.IsTrue(rules.IsAvailable(typeof(UnsupportedAdsProvider), PlatformId.YouTubePlayables));
        }
    }
}
