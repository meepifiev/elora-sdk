#if UNITY_EDITOR
using System;
using Elora.SDK.Providers;
using UnityEngine;

namespace Elora.SDK.Simulation
{
    public class SimulationDataProvider : IDataProvider
    {
        public const string StorageKey = "EloraSDK.Data";

        private readonly SimulationSettings _settings;

        public SimulationDataProvider(int maximumBytes, int recommendedBytes, SimulationSettings settings)
        {
            MaximumBytes = maximumBytes;
            RecommendedBytes = recommendedBytes;
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public int MaximumBytes { get; }
        public int RecommendedBytes { get; }

        public void Initialize(Action<ProviderState> onInitialized)
        {
            onInitialized(ProviderState.Ready);
        }

        public void Load(Action<DataLoadResult, string> onLoaded)
        {
            if (_settings.SimulateLoadFailure)
            {
                onLoaded(DataLoadResult.Failed, "");
                return;
            }

            if (_settings.EmptySaveOnStart)
            {
                onLoaded(DataLoadResult.Empty, "");
                return;
            }

            string stored = PlayerPrefs.GetString(StorageKey, "");
            onLoaded(string.IsNullOrEmpty(stored) ? DataLoadResult.Empty : DataLoadResult.Loaded, stored);
        }

        public void Save(string serialized, Action<bool> onSaved)
        {
            PlayerPrefs.SetString(StorageKey, serialized);
            PlayerPrefs.Save();
            onSaved(true);
        }
    }
}
#endif
