using System;
using System.IO;
using System.Text;
using Elora.SDK.Providers;
using UnityEngine;

namespace Elora.SDK.Mobile
{
    [Serializable]
    [ProviderPlatforms(PlatformId.RuStore)]
    public class LocalDataProvider : IDataProvider
    {
        private const string FileName = "elorasdk-save.json";
        private const string TemporarySuffix = ".new";

        private string _path = "";

        public int MaximumBytes => 0;
        public int RecommendedBytes => 0;

        public void Initialize(Action<ProviderState> onInitialized)
        {
            _path = Path.Combine(Application.persistentDataPath, FileName);
            onInitialized(ProviderState.Ready);
        }

        public void Load(Action<DataLoadResult, string> onLoaded)
        {
            try
            {
                if (File.Exists(_path) == false)
                {
                    onLoaded(DataLoadResult.Empty, "");
                    return;
                }

                string serialized = File.ReadAllText(_path, Encoding.UTF8);
                onLoaded(string.IsNullOrEmpty(serialized) ? DataLoadResult.Empty : DataLoadResult.Loaded, serialized);
            }
            catch (IOException)
            {
                onLoaded(DataLoadResult.Failed, "");
            }
            catch (UnauthorizedAccessException)
            {
                onLoaded(DataLoadResult.Failed, "");
            }
        }

        public void Save(string serialized, Action<bool> onSaved)
        {
            try
            {
                string temporary = _path + TemporarySuffix;
                File.WriteAllText(temporary, serialized ?? "", Encoding.UTF8);

                if (File.Exists(_path))
                {
                    File.Delete(_path);
                }

                File.Move(temporary, _path);
                onSaved(true);
            }
            catch (IOException)
            {
                onSaved(false);
            }
            catch (UnauthorizedAccessException)
            {
                onSaved(false);
            }
        }
    }
}
