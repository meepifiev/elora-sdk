using System;
using Elora.SDK.Tests.Fakes;
using NUnit.Framework;

namespace Elora.SDK.Tests.Core
{
    public class LanguageResolutionTests
    {
        private TestSettingsBuilder _builder;

        [SetUp]
        public void SetUp()
        {
            EloraSDK.Destroy();
            _builder = new TestSettingsBuilder();
            _builder.SupportedLanguages.Clear();
            _builder.SupportedLanguages.Add(Language.English);
            _builder.SupportedLanguages.Add(Language.Russian);
            _builder.SupportedLanguages.Add(Language.Turkish);
        }

        [TearDown]
        public void TearDown()
        {
            _builder.Cleanup();
        }

        [Test]
        public void SupportedPlatformLanguageIsUsed()
        {
            _builder.LanguageProvider = new FakeLanguageProvider("tr-TR");
            EloraSDK.Create(_builder.Build());

            Assert.AreEqual(Language.Turkish, EloraSDK.Language.Current);
        }

        [Test]
        public void ReplacementIsUsedForUnsupportedLanguage()
        {
            _builder.LanguageProvider = new FakeLanguageProvider("be");
            _builder.Replacements.Add(new LanguageReplacement(Language.Belarusian, Language.Russian));
            EloraSDK.Create(_builder.Build());

            Assert.AreEqual(Language.Russian, EloraSDK.Language.Current);
        }

        [Test]
        public void DefaultIsUsedWhenNothingMatches()
        {
            _builder.LanguageProvider = new FakeLanguageProvider("ja");
            _builder.DefaultLanguage = Language.Russian;
            EloraSDK.Create(_builder.Build());

            Assert.AreEqual(Language.Russian, EloraSDK.Language.Current);
        }

        [Test]
        public void SetChangesCurrentAndRaisesChangedOnce()
        {
            EloraSDK.Create(_builder.Build());
            int changes = 0;
            EloraSDK.Language.Changed += _ => changes++;

            EloraSDK.Language.Set(Language.Russian);
            EloraSDK.Language.Set(Language.Russian);

            Assert.AreEqual(Language.Russian, EloraSDK.Language.Current);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void SetUnsupportedLanguageThrows()
        {
            EloraSDK.Create(_builder.Build());

            Assert.Throws<ArgumentOutOfRangeException>(() => EloraSDK.Language.Set(Language.Japanese));
        }

        [Test]
        public void SupportedMatchesProjectLanguages()
        {
            _builder.SupportedLanguages.Add(Language.German);
            EloraSDK.Create(_builder.Build());

            CollectionAssert.AreEquivalent(new[] { Language.English, Language.Russian, Language.Turkish, Language.German }, EloraSDK.Language.Supported);
        }
    }
}
