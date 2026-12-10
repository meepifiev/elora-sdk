using System;
using Elora.SDK.Providers;
using Elora.SDK.Tests.Fakes;
using NUnit.Framework;

namespace Elora.SDK.Tests.Core
{
    public class GameEventsTests
    {
        private TestSettingsBuilder _builder;
        private FakeGameEventsProvider _gameplay;

        [SetUp]
        public void SetUp()
        {
            EloraSDK.Destroy();
            _gameplay = new FakeGameEventsProvider();
            _builder = new TestSettingsBuilder { GameEvents = _gameplay };
        }

        [TearDown]
        public void TearDown()
        {
            _builder.Cleanup();
        }

        [Test]
        public void GameReadyIsSentOnceAndDeferredUntilReady()
        {
            _gameplay.CompleteImmediately = false;
            EloraSDK.Create(_builder.Build());

            EloraSDK.GameEvents.GameReady();
            EloraSDK.GameEvents.GameReady();
            Assert.IsEmpty(_gameplay.Calls);

            _gameplay.Complete(ProviderState.Ready);

            CollectionAssert.AreEqual(new[] { "ready" }, _gameplay.Calls);
            Assert.IsTrue(EloraSDK.GameEvents.IsGameReady);
        }

        [Test]
        public void RestartStopsAndStartsActiveGameplay()
        {
            EloraSDK.Create(_builder.Build());

            EloraSDK.GameEvents.GameplayStarted();
            EloraSDK.GameEvents.GameplayRestarted();

            CollectionAssert.AreEqual(new[] { "start", "stop", "start" }, _gameplay.Calls);
            Assert.IsTrue(EloraSDK.GameEvents.IsGameplayActive);
        }

        [Test]
        public void RestartStartsInactiveGameplay()
        {
            EloraSDK.Create(_builder.Build());

            EloraSDK.GameEvents.GameplayRestarted();

            CollectionAssert.AreEqual(new[] { "start" }, _gameplay.Calls);
        }

        [Test]
        public void StartAndStopAreIdempotent()
        {
            EloraSDK.Create(_builder.Build());

            EloraSDK.GameEvents.GameplayStarted();
            EloraSDK.GameEvents.GameplayStarted();
            EloraSDK.GameEvents.GameplayStopped();
            EloraSDK.GameEvents.GameplayStopped();

            CollectionAssert.AreEqual(new[] { "start", "stop" }, _gameplay.Calls);
        }

        [Test]
        public void PauseSuspendsGameplayAndRestoresIt()
        {
            EloraSDK.Create(_builder.Build());
            EloraSDK.GameEvents.GameplayStarted();

            _builder.Platform.RequestPause(true);
            _builder.Platform.RequestPause(false);

            CollectionAssert.AreEqual(new[] { "start", "stop", "start" }, _gameplay.Calls);
        }

        [Test]
        public void PauseDoesNotStartGameplayThatWasNotPlaying()
        {
            EloraSDK.Create(_builder.Build());

            _builder.Platform.RequestPause(true);
            _builder.Platform.RequestPause(false);

            Assert.IsEmpty(_gameplay.Calls);
            Assert.IsFalse(EloraSDK.GameEvents.IsGameplayActive);
        }
    }
}
