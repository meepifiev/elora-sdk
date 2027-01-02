using Elora.SDK.Simulation;
using Elora.SDK.Tests.Fakes;
using NUnit.Framework;

namespace Elora.SDK.Tests.Core
{
    public class SimulationLanguageTests
    {
        private TestSettingsBuilder _builder;
        private SimulationSettings _simulation;

        [SetUp]
        public void SetUp()
        {
            _builder = new TestSettingsBuilder();
            _simulation = new SimulationSettings();
        }

        [TearDown]
        public void TearDown()
        {
            _builder.Cleanup();
        }

        [Test]
        public void DefaultLanguageIsUsedUntilOneIsChosen()
        {
            Assert.AreEqual("en", CreateProvider().LanguageCode);
        }

        [Test]
        public void ChosenLanguageIsUsed()
        {
            _simulation.LanguageCode = "ru";

            Assert.AreEqual("ru", CreateProvider().LanguageCode);
        }

        [Test]
        public void DefaultLanguageIsUsedWhenTheChosenOneIsNotSupported()
        {
            _simulation.LanguageCode = "ja";

            Assert.AreEqual("en", CreateProvider().LanguageCode);
        }

        private SimulationLanguageProvider CreateProvider()
        {
            return new SimulationLanguageProvider(_builder.Build(), _simulation);
        }
    }
}
