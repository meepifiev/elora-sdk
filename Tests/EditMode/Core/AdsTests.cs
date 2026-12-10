using System;
using Elora.SDK.Providers;
using Elora.SDK.Tests.Fakes;
using NUnit.Framework;

namespace Elora.SDK.Tests.Core
{
    public class AdsTests
    {
        private TestSettingsBuilder _builder;
        private FakeAdsProvider _ads;

        [SetUp]
        public void SetUp()
        {
            EloraSDK.Destroy();
            _ads = new FakeAdsProvider();
            _builder = new TestSettingsBuilder { Ads = _ads };
        }

        [TearDown]
        public void TearDown()
        {
            _builder.Cleanup();
        }

        [Test]
        public void ShowBeforeReadyReturnsNotReady()
        {
            _ads.CompleteImmediately = false;
            EloraSDK.Create(_builder.Build());
            AdResult? result = null;

            EloraSDK.Ads.ShowRewarded("reward", value => result = value);

            Assert.AreEqual(AdResult.NotReady, result);
            Assert.AreEqual(0, _ads.ShowCount);
        }

        [Test]
        public void UnsupportedFormatReturnsNotSupported()
        {
            _ads.SupportsRewarded = false;
            EloraSDK.Create(_builder.Build());
            AdResult? result = null;

            EloraSDK.Ads.ShowRewarded("reward", value => result = value);

            Assert.AreEqual(AdResult.NotSupported, result);
        }

        [Test]
        public void SecondShowWhileFirstPendingReturnsNotShown()
        {
            EloraSDK.Create(_builder.Build());
            AdResult? second = null;

            EloraSDK.Ads.ShowRewarded("first", _ => { });
            EloraSDK.Ads.ShowRewarded("second", value => second = value);

            Assert.AreEqual(AdResult.NotShown, second);
            Assert.AreEqual(1, _ads.ShowCount);
            Assert.AreEqual("first", _ads.LastRewardId);
        }

        [Test]
        public void PauseAndGameplayAreHeldDuringShow()
        {
            EloraSDK.Create(_builder.Build());
            EloraSDK.GameEvents.GameplayStarted();
            AdResult? result = null;

            EloraSDK.Ads.ShowRewarded("reward", value => result = value);

            Assert.IsTrue(EloraSDK.Ads.IsShowing);
            Assert.IsTrue(EloraSDK.Pause.IsPaused);
            Assert.IsFalse(EloraSDK.GameEvents.IsGameplayActive);

            _ads.CompleteShow(AdResult.Rewarded);

            Assert.AreEqual(AdResult.Rewarded, result);
            Assert.IsFalse(EloraSDK.Ads.IsShowing);
            Assert.IsFalse(EloraSDK.Pause.IsPaused);
            Assert.IsTrue(EloraSDK.GameEvents.IsGameplayActive);
        }

        [Test]
        public void CallbackExceptionDoesNotKeepPause()
        {
            EloraSDK.Create(_builder.Build());

            EloraSDK.Ads.ShowInterstitial(_ => throw new InvalidOperationException("game bug"));
            _ads.CompleteShow(AdResult.Shown);

            Assert.IsFalse(EloraSDK.Pause.IsPaused);
            Assert.IsFalse(EloraSDK.Ads.IsShowing);
        }

        [Test]
        public void ProviderCompletingTwiceInvokesCallbackOnce()
        {
            EloraSDK.Create(_builder.Build());
            int calls = 0;

            EloraSDK.Ads.ShowInterstitial(_ => calls++);
            _ads.CompleteShow(AdResult.Shown);

            Assert.AreEqual(1, calls);
        }

        [Test]
        public void OpenedAndClosedEventsFireAroundShow()
        {
            EloraSDK.Create(_builder.Build());
            int opened = 0;
            int closed = 0;
            EloraSDK.Ads.Opened += () => opened++;
            EloraSDK.Ads.Closed += () => closed++;

            EloraSDK.Ads.ShowInterstitial();
            Assert.AreEqual(1, opened);
            Assert.AreEqual(0, closed);

            _ads.CompleteShow(AdResult.Shown);
            Assert.AreEqual(1, closed);
        }

        [Test]
        public void InterstitialOnCooldownIsNotShownAndDoesNotPause()
        {
            EloraSDK.Create(_builder.Build());
            _ads.IsInterstitialReady = false;
            int opened = 0;
            int closed = 0;
            EloraSDK.Ads.Opened += () => opened++;
            EloraSDK.Ads.Closed += () => closed++;
            AdResult? result = null;

            EloraSDK.Ads.ShowInterstitial(value => result = value);

            Assert.AreEqual(AdResult.NotShown, result);
            Assert.IsFalse(EloraSDK.Pause.IsPaused);
            Assert.IsFalse(EloraSDK.Ads.IsShowing);
            Assert.AreEqual(0, opened);
            Assert.AreEqual(0, closed);
        }
    }
}
