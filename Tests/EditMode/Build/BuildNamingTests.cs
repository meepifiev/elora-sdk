using Elora.SDK.Editor.Build;
using Elora.SDK.Editor.Configuration;
using NUnit.Framework;
using UnityEngine;

namespace Elora.SDK.Tests.Build
{
    public class BuildNamingTests
    {
        private readonly SdkBuildService _builds = new SdkBuildService();
        private EloraSDKEditorSettings _settings;
        private string _pattern;
        private SdkConfiguration _configuration;

        [SetUp]
        public void SetUp()
        {
            _settings = EloraSDKEditorSettings.instance;
            _pattern = _settings.BuildNamePattern;
            _configuration = ScriptableObject.CreateInstance<SdkConfiguration>();
            _configuration.DisplayName = "Yandex Games";
        }

        [TearDown]
        public void TearDown()
        {
            _settings.BuildNamePattern = _pattern;
            Object.DestroyImmediate(_configuration);
        }

        [Test]
        public void ResolvesConfigurationAndBuildNumber()
        {
            _settings.BuildNamePattern = "{configuration}_b{build}";

            Assert.AreEqual("YandexGames_b7", _builds.ResolveName(_settings, _configuration, 7));
        }

        [Test]
        public void MissingConfigurationResolvesAsEditor()
        {
            _settings.BuildNamePattern = "{configuration}_b{build}";

            Assert.AreEqual("Editor_b1", _builds.ResolveName(_settings, null, 1));
        }

        [Test]
        public void InvalidFileNameCharactersAreReplaced()
        {
            _settings.BuildNamePattern = "a/b:{build}";

            StringAssert.DoesNotContain("/", _builds.ResolveName(_settings, _configuration, 2));
        }

        [Test]
        public void EmptyPatternFallsBackToDefault()
        {
            _settings.BuildNamePattern = " ";

            Assert.AreEqual(EloraSDKEditorSettings.DefaultBuildNamePattern, _settings.BuildNamePattern);
        }

        [Test]
        public void DefaultNameCarriesPlatformAndSdkVersion()
        {
            _settings.BuildNamePattern = "";
            string product = UnityEditor.PlayerSettings.productName.Replace(" ", "");

            Assert.AreEqual(product + "[YandexGames]-EloraSDK[" + EloraSDK.Version + "]", _builds.ResolveName(_settings, _configuration, 3));
        }
    }
}
