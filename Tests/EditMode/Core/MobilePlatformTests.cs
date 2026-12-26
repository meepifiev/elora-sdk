using Elora.SDK.Editor.Configuration;
using Elora.SDK.Mobile;
using Elora.SDK.Providers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Elora.SDK.Tests.Core
{
    public class MobilePlatformTests
    {
        [Test]
        public void PhonesAndTabletsAreToldApartByDiagonal()
        {
            ScreenDeviceType screen = new ScreenDeviceType(7f);

            Assert.AreEqual(DeviceType.Mobile, screen.Of(1080, 2400, 400f));
            Assert.AreEqual(DeviceType.Tablet, screen.Of(1600, 2560, 280f));
            Assert.AreEqual(DeviceType.Mobile, screen.Of(1600, 2560, 0f));
        }

        [Test]
        public void SystemLanguagesBecomeCodesTheSdkUnderstands()
        {
            SystemLanguageCodes codes = new SystemLanguageCodes();
            LanguageCodes languages = new LanguageCodes();

            Assert.AreEqual("ru", codes.Of(SystemLanguage.Russian));
            Assert.AreEqual("", codes.Of(SystemLanguage.Unknown));
            Assert.IsTrue(languages.TryParse(codes.Of(SystemLanguage.ChineseSimplified), out Language language));
            Assert.AreEqual(Language.ChineseSimplified, language);
        }

        [Test]
        public void RuStoreIsAnAndroidPlatformWithLocalSaves()
        {
            PlatformCatalog catalog = new PlatformCatalog();
            SdkConfiguration configuration = ScriptableObject.CreateInstance<SdkConfiguration>();

            try
            {
                new ProviderDefaults().Apply(configuration, PlatformId.RuStore);

                Assert.AreEqual(BuildTarget.Android, catalog.TargetOf(PlatformId.RuStore));
                Assert.AreEqual(BuildTarget.WebGL, catalog.TargetOf(PlatformId.YandexGames));
                Assert.IsInstanceOf<RuStorePlatformProvider>(configuration.PlatformProvider);
                Assert.IsInstanceOf<LocalDataProvider>(configuration.Data);
                Assert.IsInstanceOf<DeviceLanguageProvider>(configuration.LanguageProvider);
                Assert.IsInstanceOf<UnsupportedAdsProvider>(configuration.Ads);
                Assert.AreEqual("ELORASDK_RUSTORE", configuration.DefineSymbol);
                Assert.AreEqual("RuStore Platform", new Elora.SDK.Editor.Toolkit.Data.ProviderCatalog().DisplayName(typeof(RuStorePlatformProvider)));
            }
            finally
            {
                Object.DestroyImmediate(configuration);
            }
        }

        [Test]
        public void BrandNamesStayInOneWord()
        {
            Assert.AreEqual("YooKassa Payments", new Elora.SDK.Editor.Toolkit.Data.ProviderCatalog().DisplayName(typeof(YooKassaPaymentsProvider)));
        }

        private class YooKassaPaymentsProvider
        {
        }
    }
}
