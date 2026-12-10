using Elora.SDK.Tests.Fakes;
using NUnit.Framework;

namespace Elora.SDK.Tests.Core
{
    public class FlagsTests
    {
        private TestSettingsBuilder _builder;
        private FakeFlagsProvider _flags;

        [SetUp]
        public void SetUp()
        {
            EloraSDK.Destroy();
            _flags = new FakeFlagsProvider();
            _builder = new TestSettingsBuilder { Flags = _flags };
            _builder.FlagDefinitions.Add(new FlagDefinition("tutorial_enabled", FlagType.Bool, "true"));
            _builder.FlagDefinitions.Add(new FlagDefinition("ads_interval", FlagType.Int, "60"));
        }

        [TearDown]
        public void TearDown()
        {
            _builder.Cleanup();
        }

        [Test]
        public void PlatformValueOverridesDefault()
        {
            _flags.Values["ads_interval"] = "90";
            EloraSDK.Create(_builder.Build());

            Assert.AreEqual(90, EloraSDK.Flags.GetInt("ads_interval"));
        }

        [Test]
        public void DefaultIsUsedWhenPlatformHasNoValue()
        {
            EloraSDK.Create(_builder.Build());

            Assert.IsTrue(EloraSDK.Flags.GetBool("tutorial_enabled"));
            Assert.AreEqual(60, EloraSDK.Flags.GetInt("ads_interval"));
            Assert.IsTrue(EloraSDK.Flags.HasKey("ads_interval"));
        }

        [Test]
        public void UnknownKeyReturnsArgumentDefault()
        {
            EloraSDK.Create(_builder.Build());

            Assert.AreEqual(1.5f, EloraSDK.Flags.GetFloat("missing", 1.5f), 0.0001f);
            Assert.AreEqual("x", EloraSDK.Flags.GetString("missing", "x"));
            Assert.IsFalse(EloraSDK.Flags.HasKey("missing"));
        }

        [Test]
        public void DefaultsWorkWithoutFlagsProvider()
        {
            _builder.Flags = null;
            EloraSDK.Create(_builder.Build());

            Assert.IsFalse(EloraSDK.Platform.Supports(Capability.Flags));
            Assert.AreEqual(60, EloraSDK.Flags.GetInt("ads_interval"));
        }

        [Test]
        public void ProviderReceivesDeclaredDefaults()
        {
            EloraSDK.Create(_builder.Build());

            Assert.IsNotNull(_flags.ConfiguredFlags);
            Assert.AreEqual(_builder.FlagDefinitions.Count, _flags.ConfiguredFlags.Count);
        }
    }
}
