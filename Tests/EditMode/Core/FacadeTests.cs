using System;
using System.Collections.Generic;
using Elora.SDK.Providers;
using Elora.SDK.Tests.Fakes;
using NUnit.Framework;

namespace Elora.SDK.Tests.Core
{
    public class FacadeTests
    {
        private TestSettingsBuilder _builder;

        [SetUp]
        public void SetUp()
        {
            EloraSDK.Destroy();
            _builder = new TestSettingsBuilder();
        }

        [TearDown]
        public void TearDown()
        {
            _builder.Cleanup();
        }

        [Test]
        public void AccessingModuleBeforeCreateThrows()
        {
            Assert.Throws<InvalidOperationException>(() => EloraSDK.Ads.ShowInterstitial(value => { }));
            Assert.Throws<InvalidOperationException>(() => EloraSDK.Data.GetInt("coins"));
            Assert.Throws<InvalidOperationException>(() => EloraSDK.WhenReady(() => { }));
        }

        [Test]
        public void AccessingModuleAfterDestroyThrows()
        {
            EloraSDK.Create(_builder.Build());
            EloraSDK.Destroy();

            Assert.Throws<InvalidOperationException>(() => EloraSDK.Ads.ShowInterstitial(value => { }));
        }

        [Test]
        public void StateIsSafeToReadBeforeCreate()
        {
            Assert.IsFalse(EloraSDK.IsCreated);
            Assert.IsFalse(EloraSDK.IsReady);
            Assert.DoesNotThrow(() => { LogLevel level = EloraSDK.LogLevel; });
        }

        [Test]
        public void CreateTwiceThrows()
        {
            EloraSDK.Create(_builder.Build());

            Assert.Throws<InvalidOperationException>(() => EloraSDK.Create(_builder.Build()));
        }

        [Test]
        public void ReadyWhenEveryProviderAnswered()
        {
            EloraSDK.Create(_builder.Build());

            Assert.IsTrue(EloraSDK.IsReady);
            Assert.AreEqual(ModuleState.Ready, EloraSDK.Platform.State);
            Assert.AreEqual(ModuleState.Unsupported, EloraSDK.Ads.State);
            Assert.AreEqual(PlatformId.YandexGames, EloraSDK.Platform.Current);
        }

        [Test]
        public void WhenReadyRunsCallbacksInRegistrationOrder()
        {
            _builder.Platform.CompleteImmediately = false;
            EloraSDK.Create(_builder.Build());
            List<int> order = new List<int>();

            EloraSDK.WhenReady(() => order.Add(1));
            EloraSDK.WhenReady(() => order.Add(2));
            EloraSDK.WhenReady(() => order.Add(3));

            Assert.IsFalse(EloraSDK.IsReady);
            Assert.IsEmpty(order);

            _builder.Platform.Complete(ProviderState.Ready);

            Assert.IsTrue(EloraSDK.IsReady);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, order);
        }

        [Test]
        public void WhenReadyAfterReadyRunsImmediately()
        {
            EloraSDK.Create(_builder.Build());
            bool called = false;

            EloraSDK.WhenReady(() => called = true);

            Assert.IsTrue(called);
        }

        [Test]
        public void TimeoutMarksPendingModulesFailedAndFiresReady()
        {
            _builder.Platform.CompleteImmediately = false;
            _builder.InitializationTimeoutSeconds = 1f;
            EloraSDK.Create(_builder.Build());
            bool called = false;
            EloraSDK.WhenReady(() => called = true);

            EloraSDK.Current.Tick(0.5f);
            Assert.IsFalse(EloraSDK.IsReady);

            EloraSDK.Current.Tick(0.6f);

            Assert.IsTrue(EloraSDK.IsReady);
            Assert.IsTrue(called);
            Assert.AreEqual(ModuleState.Failed, EloraSDK.Platform.State);
        }

        [Test]
        public void LateAnswerAfterTimeoutTurnsModuleReady()
        {
            _builder.Platform.CompleteImmediately = false;
            _builder.InitializationTimeoutSeconds = 1f;
            EloraSDK.Create(_builder.Build());
            EloraSDK.Current.Tick(2f);

            _builder.Platform.Complete(ProviderState.Ready);

            Assert.AreEqual(ModuleState.Ready, EloraSDK.Platform.State);
        }

        [Test]
        public void DestroyAllowsCreateAgain()
        {
            EloraSDK.Create(_builder.Build());
            EloraSDK.Destroy();

            Assert.IsFalse(EloraSDK.IsCreated);
            EloraSDK.Create(_builder.Build());
            Assert.IsTrue(EloraSDK.IsCreated);
        }

        [Test]
        public void ModuleAccessWithoutCreateThrowsEverywhere()
        {
            EloraSDK.Destroy();

            Assert.IsFalse(EloraSDK.IsCreated);
            Assert.IsFalse(EloraSDK.IsReady);
            Assert.Throws<InvalidOperationException>(() => { bool supported = EloraSDK.Ads.IsSupported; });
            Assert.Throws<InvalidOperationException>(() => { ModuleState state = EloraSDK.Data.State; });
            Assert.Throws<InvalidOperationException>(() => EloraSDK.Data.HasKey("any"));
        }

        [Test]
        public void UnsubscribingAfterDestroyNeedsTheCreatedCheck()
        {
            EloraSDK.Destroy();

            Assert.Throws<InvalidOperationException>(() => EloraSDK.Language.Changed -= OnLanguageChanged);

            Assert.DoesNotThrow(() =>
            {
                if (EloraSDK.IsCreated)
                {
                    EloraSDK.Language.Changed -= OnLanguageChanged;
                    EloraSDK.Pause.Changed -= OnPauseChanged;
                    EloraSDK.Data.Loaded -= OnDataLoaded;
                }
            });
        }

        [Test]
        public void WhenReadyWithoutCreateThrows()
        {
            EloraSDK.Destroy();

            Assert.Throws<InvalidOperationException>(() => EloraSDK.WhenReady(() => { }));
        }

        private void OnLanguageChanged(Language language)
        {
        }

        private void OnPauseChanged(bool paused)
        {
        }

        private void OnDataLoaded()
        {
        }
    }
}
