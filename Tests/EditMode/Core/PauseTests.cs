using System;
using Elora.SDK.Services;
using Elora.SDK.Tests.Fakes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elora.SDK.Tests.Core
{
    public class PauseTests
    {
        private const string EventSystemTypeName = "UnityEngine.EventSystems.EventSystem, UnityEngine.UI";

        private TestSettingsBuilder _builder;
        private GameObject _eventSystemObject;

        private static PauseService Pause => (PauseService)EloraSDK.Pause;

        [SetUp]
        public void SetUp()
        {
            EloraSDK.Destroy();
            _builder = new TestSettingsBuilder();
        }

        [TearDown]
        public void TearDown()
        {
            EloraSDK.Destroy();

            if (_eventSystemObject != null)
            {
                UnityEngine.Object.DestroyImmediate(_eventSystemObject);
            }

            _builder.Cleanup();
        }

        [Test]
        public void HoldPausesAndDisposeResumes()
        {
            EloraSDK.Create(_builder.Build());
            int changes = 0;
            EloraSDK.Pause.Changed += _ => changes++;

            IDisposable hold = Pause.Hold(PauseSources.Advertisement);

            Assert.IsTrue(EloraSDK.Pause.IsPaused);
            Assert.AreEqual(1, changes);

            hold.Dispose();

            Assert.IsFalse(EloraSDK.Pause.IsPaused);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void SameSourceTwiceChangesOnce()
        {
            EloraSDK.Create(_builder.Build());
            int changes = 0;
            EloraSDK.Pause.Changed += _ => changes++;

            Pause.Set(PauseSources.Focus, true);
            Pause.Set(PauseSources.Focus, true);

            Assert.AreEqual(1, changes);
            Assert.AreEqual(1, EloraSDK.Pause.Sources.Count);
        }

        [Test]
        public void ResumesOnlyWhenEverySourceReleased()
        {
            EloraSDK.Create(_builder.Build());
            Pause.Set(PauseSources.Advertisement, true);
            _builder.Platform.RequestPause(true);

            Pause.Set(PauseSources.Advertisement, false);
            Assert.IsTrue(EloraSDK.Pause.IsPaused);

            _builder.Platform.RequestPause(false);
            Assert.IsFalse(EloraSDK.Pause.IsPaused);
        }

        [Test]
        public void TimeScaleFollowsPauseAndKeepsGameValue()
        {
            EloraSDK.Create(_builder.Build());
            EloraSDK.Time.Scale = 0.3f;
            Assert.AreEqual(0.3f, Time.timeScale, 0.0001f);

            _builder.Platform.RequestPause(true);
            Assert.AreEqual(0f, Time.timeScale, 0.0001f);
            Assert.AreEqual(0.3f, EloraSDK.Time.Scale, 0.0001f);

            EloraSDK.Time.Scale = 0f;
            _builder.Platform.RequestPause(false);
            Assert.AreEqual(0f, Time.timeScale, 0.0001f);
        }

        [Test]
        public void TimeScaleOptionOffKeepsTimeRunning()
        {
            _builder.PauseTimeScale = false;
            EloraSDK.Create(_builder.Build());

            _builder.Platform.RequestPause(true);

            Assert.AreEqual(1f, Time.timeScale, 0.0001f);
        }

        [Test]
        public void RenderingStopsWhilePaused()
        {
            int interval = OnDemandRendering.renderFrameInterval;

            try
            {
                OnDemandRendering.renderFrameInterval = 2;
                EloraSDK.Create(_builder.Build());

                _builder.Platform.RequestPause(true);
                Assert.Greater(OnDemandRendering.renderFrameInterval, 1000);

                _builder.Platform.RequestPause(false);
                Assert.AreEqual(2, OnDemandRendering.renderFrameInterval);
            }
            finally
            {
                OnDemandRendering.renderFrameInterval = interval;
            }
        }

        [Test]
        public void RenderingOptionOffKeepsFramesComing()
        {
            int interval = OnDemandRendering.renderFrameInterval;

            try
            {
                OnDemandRendering.renderFrameInterval = 1;
                _builder.PauseRendering = false;
                EloraSDK.Create(_builder.Build());

                _builder.Platform.RequestPause(true);

                Assert.AreEqual(1, OnDemandRendering.renderFrameInterval);
            }
            finally
            {
                OnDemandRendering.renderFrameInterval = interval;
            }
        }

        [TestCase(RuntimePlatform.WebGLPlayer, true)]
        [TestCase(RuntimePlatform.OSXEditor, true)]
        [TestCase(RuntimePlatform.Android, false)]
        [TestCase(RuntimePlatform.IPhonePlayer, false)]
        public void RenderingStopsOnlyOutsideNativeMobile(RuntimePlatform platform, bool expected)
        {
            Assert.AreEqual(expected, DeviceService.CanStopRendering(platform));
        }

        [Test]
        public void InputBlockingSurvivesOutsideWebGl()
        {
            EloraSDK.Create(_builder.Build());

            Assert.DoesNotThrow(() => _builder.Platform.RequestPause(true));
            Assert.IsTrue(EloraSDK.Pause.IsPaused);

            Assert.DoesNotThrow(() => _builder.Platform.RequestPause(false));
            Assert.IsFalse(EloraSDK.Pause.IsPaused);
        }

        [Test]
        public void AudioIsSilentWhilePaused()
        {
            EloraSDK.Create(_builder.Build());
            EloraSDK.Audio.Volume = 0.8f;
            Assert.AreEqual(0.8f, AudioListener.volume, 0.0001f);

            _builder.Platform.RequestPause(true);
            Assert.AreEqual(0f, AudioListener.volume, 0.0001f);
            Assert.IsTrue(AudioListener.pause);
            Assert.AreEqual(0.8f, EloraSDK.Audio.Volume, 0.0001f);

            _builder.Platform.RequestPause(false);
            Assert.AreEqual(0.8f, AudioListener.volume, 0.0001f);
            Assert.IsFalse(AudioListener.pause);
        }

        [Test]
        public void GameAudioPauseSurvivesSystemPause()
        {
            EloraSDK.Create(_builder.Build());
            EloraSDK.Audio.Paused = true;

            _builder.Platform.RequestPause(true);
            _builder.Platform.RequestPause(false);

            Assert.IsTrue(AudioListener.pause);

            EloraSDK.Audio.Paused = false;
            Assert.IsFalse(AudioListener.pause);
        }

        [Test]
        public void AudioOptionOffKeepsAudioPlaying()
        {
            _builder.PauseAudio = false;
            EloraSDK.Create(_builder.Build());
            EloraSDK.Audio.Volume = 0.8f;

            _builder.Platform.RequestPause(true);

            Assert.IsFalse(AudioListener.pause);
            Assert.AreEqual(0.8f, AudioListener.volume, 0.0001f);
        }

        [Test]
        public void EventSystemIsDisabledWhilePausedAndRestored()
        {
            Behaviour eventSystem = CreateEventSystem(true);
            EloraSDK.Create(_builder.Build());

            _builder.Platform.RequestPause(true);
            Assert.IsFalse(eventSystem.enabled);

            _builder.Platform.RequestPause(false);
            Assert.IsTrue(eventSystem.enabled);
        }

        [Test]
        public void EventSystemDisabledByGameStaysDisabled()
        {
            Behaviour eventSystem = CreateEventSystem(false);
            EloraSDK.Create(_builder.Build());

            _builder.Platform.RequestPause(true);
            _builder.Platform.RequestPause(false);

            Assert.IsFalse(eventSystem.enabled);
        }

        [Test]
        public void EventSystemOptionOffLeavesEventSystemEnabled()
        {
            _builder.DisableEventSystemOnPause = false;
            Behaviour eventSystem = CreateEventSystem(true);
            EloraSDK.Create(_builder.Build());

            _builder.Platform.RequestPause(true);

            Assert.IsTrue(eventSystem.enabled);
        }

        [Test]
        public void PlatformPauseRequestUsesPlatformSource()
        {
            EloraSDK.Create(_builder.Build());
            _builder.Platform.RequestPause(true);

            Assert.IsTrue(EloraSDK.Pause.IsPaused);
            CollectionAssert.Contains(EloraSDK.Pause.Sources, PauseSources.Platform);

            _builder.Platform.RequestPause(false);

            Assert.IsFalse(EloraSDK.Pause.IsPaused);
        }

        [Test]
        public void ContinuePromptKeepsPlatformPause()
        {
            EloraSDK.Create(_builder.Build());
            _builder.Platform.RequestPause(true);
            bool continued = false;

            EloraSDK.Pause.ShowContinuePrompt(() => continued = true);

            Assert.IsTrue(continued);
            Assert.IsTrue(EloraSDK.Pause.IsPaused);
            Assert.AreEqual(1, _builder.Platform.ContinuePromptCount);

            _builder.Platform.RequestPause(false);

            Assert.IsFalse(EloraSDK.Pause.IsPaused);
        }

        [Test]
        public void GameplaySuspendsDuringPauseAndResumes()
        {
            EloraSDK.Create(_builder.Build());
            EloraSDK.GameEvents.GameplayStarted();
            Assert.IsTrue(EloraSDK.GameEvents.IsGameplayActive);

            _builder.Platform.RequestPause(true);
            Assert.IsFalse(EloraSDK.GameEvents.IsGameplayActive);

            _builder.Platform.RequestPause(false);
            Assert.IsTrue(EloraSDK.GameEvents.IsGameplayActive);
        }

        private Behaviour CreateEventSystem(bool enabled)
        {
            Type eventSystemType = Type.GetType(EventSystemTypeName);

            if (eventSystemType == null)
            {
                Assert.Ignore("UGUI is not installed.");
            }

            _eventSystemObject = new GameObject("EventSystem");
            Behaviour eventSystem = (Behaviour)_eventSystemObject.AddComponent(eventSystemType);
            eventSystem.enabled = enabled;
            return eventSystem;
        }
    }
}
