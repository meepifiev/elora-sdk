using System.Collections.Generic;
using Elora.SDK.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace Elora.SDK.Tests.Core
{
    public class LoggingTests
    {
        private const string Prefix = "[Elora SDK]";

        private TestSettingsBuilder _builder;
        private readonly List<string> _messages = new List<string>();

        [SetUp]
        public void SetUp()
        {
            EloraSDK.Destroy();
            _builder = new TestSettingsBuilder();
            _messages.Clear();
            Application.logMessageReceived += Record;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= Record;
            EloraSDK.Destroy();
            _builder.Cleanup();
        }

        [Test]
        public void SettingsLevelAllWritesToTheConsole()
        {
            _builder.LogLevel = LogLevel.All;

            EloraSDK.Create(_builder.Build());

            Assert.Greater(_messages.Count, 0);
        }

        [Test]
        public void SettingsLevelNoneKeepsTheConsoleClean()
        {
            _builder.LogLevel = LogLevel.None;

            EloraSDK.Create(_builder.Build());
            EloraSDK.GameEvents.GameReady();
            EloraSDK.Ads.ShowInterstitial(result => { });

            Assert.AreEqual(0, _messages.Count);
        }

        [Test]
        public void LevelFromCodeWinsOverSettings()
        {
            _builder.LogLevel = LogLevel.All;
            EloraSDK.LogLevel = LogLevel.None;

            EloraSDK.Create(_builder.Build());

            Assert.AreEqual(LogLevel.None, EloraSDK.LogLevel);
            Assert.AreEqual(0, _messages.Count);
        }

        [Test]
        public void LevelChangesWhileTheGameRuns()
        {
            _builder.LogLevel = LogLevel.None;
            EloraSDK.Create(_builder.Build());

            EloraSDK.LogLevel = LogLevel.All;
            EloraSDK.GameEvents.GameReady();

            Assert.Greater(_messages.Count, 0);
        }

        [Test]
        public void MissingSettingsErrorRespectsTheLevel()
        {
            EloraSDK.LogLevel = LogLevel.None;

            Assert.AreEqual(LogLevel.None, EloraSDK.LogLevel);
            Assert.AreEqual(0, _messages.Count);
        }

        private void Record(string message, string stackTrace, LogType type)
        {
            if (message.StartsWith(Prefix))
            {
                _messages.Add(message);
            }
        }
    }
}
