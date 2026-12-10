using System;
using Elora.SDK.Tests.Fakes;
using NUnit.Framework;

namespace Elora.SDK.Tests.Core
{
    public class DataTests
    {
        [Serializable]
        public class Profile
        {
            public string name = "";
            public int level;
            public float progress;
        }

        private TestSettingsBuilder _builder;
        private FakeDataProvider _data;

        [SetUp]
        public void SetUp()
        {
            EloraSDK.Destroy();
            _data = new FakeDataProvider();
            _builder = new TestSettingsBuilder { Data = _data };
        }

        [TearDown]
        public void TearDown()
        {
            _builder.Cleanup();
        }

        [Test]
        public void EmptyLoadIsReadyAndWritable()
        {
            EloraSDK.Create(_builder.Build());

            Assert.AreEqual(DataState.Empty, EloraSDK.Data.LoadState);
            Assert.AreEqual(ModuleState.Ready, EloraSDK.Data.State);

            EloraSDK.Data.SetInt("Money", 5);
            Assert.AreEqual(5, EloraSDK.Data.GetInt("Money"));
            Assert.IsTrue(EloraSDK.Data.IsDirty);
        }

        [Test]
        public void ValuesRoundTripThroughSaveAndLoad()
        {
            EloraSDK.Create(_builder.Build());
            EloraSDK.Data.SetInt("Money", 1200);
            EloraSDK.Data.SetFloat("Volume", 0.5f);
            EloraSDK.Data.SetBool("Tutorial", true);
            EloraSDK.Data.SetString("Name", "Игрок \"один\"");
            EloraSDK.Data.SetObject("Profile", new Profile { name = "Player", level = 27, progress = 0.75f });
            bool? saved = null;

            EloraSDK.Data.Save(success => saved = success);

            Assert.IsTrue(saved);
            Assert.IsFalse(EloraSDK.Data.IsDirty);
            Assert.AreEqual(1, _data.SaveCount);

            EloraSDK.Destroy();
            FakeDataProvider reloaded = new FakeDataProvider { LoadResult = Providers.DataLoadResult.Loaded, LoadPayload = _data.LastSaved };
            _builder.Data = reloaded;
            EloraSDK.Create(_builder.Build());

            Assert.AreEqual(DataState.Loaded, EloraSDK.Data.LoadState);
            Assert.AreEqual(1200, EloraSDK.Data.GetInt("Money"));
            Assert.AreEqual(0.5f, EloraSDK.Data.GetFloat("Volume"), 0.0001f);
            Assert.IsTrue(EloraSDK.Data.GetBool("Tutorial"));
            Assert.AreEqual("Игрок \"один\"", EloraSDK.Data.GetString("Name"));

            Profile profile = EloraSDK.Data.GetObject<Profile>("Profile");
            Assert.AreEqual("Player", profile.name);
            Assert.AreEqual(27, profile.level);
            Assert.AreEqual(0.75f, profile.progress, 0.0001f);
        }

        [Test]
        public void MissingKeysReturnDefaults()
        {
            EloraSDK.Create(_builder.Build());

            Assert.AreEqual(7, EloraSDK.Data.GetInt("Missing", 7));
            Assert.AreEqual("x", EloraSDK.Data.GetString("Missing", "x"));
            Assert.IsNull(EloraSDK.Data.GetObject<Profile>("Missing"));
            Assert.IsFalse(EloraSDK.Data.HasKey("Missing"));
        }

        [Test]
        public void WriteBeforeReadyIsIgnored()
        {
            _data.CompleteImmediately = false;
            EloraSDK.Create(_builder.Build());

            EloraSDK.Data.SetInt("Money", 5);
            _data.Complete(Providers.ProviderState.Ready);

            Assert.AreEqual(0, EloraSDK.Data.GetInt("Money"));
            Assert.IsFalse(EloraSDK.Data.IsDirty);
        }

        [Test]
        public void FailedLoadBlocksWritingToStorage()
        {
            _data.LoadResult = Providers.DataLoadResult.Failed;
            EloraSDK.Create(_builder.Build());
            bool? saved = null;

            EloraSDK.Data.SetInt("Money", 5);
            EloraSDK.Data.Save(success => saved = success);

            Assert.AreEqual(DataState.Failed, EloraSDK.Data.LoadState);
            Assert.AreEqual(5, EloraSDK.Data.GetInt("Money"));
            Assert.IsFalse(saved);
            Assert.AreEqual(0, _data.SaveCount);
        }

        [Test]
        public void FailedLoadIsRetriedAndReplacesMemory()
        {
            _data.LoadResult = Providers.DataLoadResult.Failed;
            EloraSDK.Create(_builder.Build());
            EloraSDK.Data.SetInt("Money", 5);

            _data.LoadResult = Providers.DataLoadResult.Loaded;
            _data.LoadPayload = "{\"format\":1,\"revision\":3,\"values\":{\"Money\":99}}";
            EloraSDK.Current.Tick(31f);

            Assert.AreEqual(DataState.Loaded, EloraSDK.Data.LoadState);
            Assert.AreEqual(99, EloraSDK.Data.GetInt("Money"));
            Assert.AreEqual(2, _data.LoadCount);
        }

        [Test]
        public void CorruptedDocumentIsTreatedAsFailed()
        {
            _data.LoadResult = Providers.DataLoadResult.Loaded;
            _data.LoadPayload = "{not json";
            EloraSDK.Create(_builder.Build());

            Assert.AreEqual(DataState.Failed, EloraSDK.Data.LoadState);
        }

        [Test]
        public void SizeLimitBlocksSave()
        {
            _data.MaximumBytes = 10;
            EloraSDK.Create(_builder.Build());
            bool? saved = null;

            EloraSDK.Data.SetString("Big", new string('x', 100));
            EloraSDK.Data.Save(success => saved = success);

            Assert.IsFalse(saved);
            Assert.AreEqual(0, _data.SaveCount);
        }

        [Test]
        public void AutosaveSavesAfterDelay()
        {
            _builder.AutosaveDelaySeconds = 0.5f;
            EloraSDK.Create(_builder.Build());

            EloraSDK.Data.SetInt("Money", 5);
            EloraSDK.Current.Tick(0.3f);
            Assert.AreEqual(0, _data.SaveCount);

            EloraSDK.Current.Tick(0.3f);
            Assert.AreEqual(1, _data.SaveCount);
            Assert.IsFalse(EloraSDK.Data.IsDirty);
        }

        [Test]
        public void WriteDuringSaveKeepsDirty()
        {
            _builder.AutosaveDelaySeconds = 0f;
            EloraSDK.Create(_builder.Build());
            EloraSDK.Data.SetInt("Money", 1);

            EloraSDK.Data.Saved += _ => EloraSDK.Data.SetInt("Money", 2);
            EloraSDK.Data.Save();

            Assert.IsTrue(EloraSDK.Data.IsDirty);
        }

        [Test]
        public void UnimportantWriteDoesNotStartAutosave()
        {
            _builder.AutosaveDelaySeconds = 0.5f;
            EloraSDK.Create(_builder.Build());

            EloraSDK.Data.SetInt("Progress", 7, important: false);
            EloraSDK.Current.Tick(5f);

            Assert.AreEqual(0, _data.SaveCount);
            Assert.IsTrue(EloraSDK.Data.IsDirty);
            Assert.AreEqual(7, EloraSDK.Data.GetInt("Progress"));
        }

        [Test]
        public void UnimportantWriteIsSavedWithTheNextImportantOne()
        {
            _builder.AutosaveDelaySeconds = 0.5f;
            EloraSDK.Create(_builder.Build());

            EloraSDK.Data.SetInt("Progress", 7, important: false);
            EloraSDK.Data.SetInt("Money", 100);
            EloraSDK.Current.Tick(1f);

            Assert.AreEqual(1, _data.SaveCount);
            StringAssert.Contains("Progress", _data.LastSaved);
            Assert.IsFalse(EloraSDK.Data.IsDirty);
        }

        [Test]
        public void UnimportantWriteIsSavedByExplicitSave()
        {
            EloraSDK.Create(_builder.Build());

            EloraSDK.Data.SetString("Checkpoint", "b3", important: false);
            EloraSDK.Data.Save();

            Assert.AreEqual(1, _data.SaveCount);
            StringAssert.Contains("Checkpoint", _data.LastSaved);
            Assert.IsFalse(EloraSDK.Data.IsDirty);
        }
    }
}
