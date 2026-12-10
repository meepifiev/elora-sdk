#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elora.SDK.Simulation
{
    [Serializable]
    public class SimulationPurchaseStore
    {
        public const string StorageKey = "EloraSDK.Simulation.Purchases";

        [SerializeField] private List<SimulationPurchaseRecord> _records = new List<SimulationPurchaseRecord>();

        public List<SimulationPurchaseRecord> Records => _records;

        public void Load()
        {
            string stored = PlayerPrefs.GetString(StorageKey, "");

            if (string.IsNullOrEmpty(stored))
            {
                _records = new List<SimulationPurchaseRecord>();
                return;
            }

            JsonUtility.FromJsonOverwrite(stored, this);
            _records ??= new List<SimulationPurchaseRecord>();
        }

        public void Save()
        {
            PlayerPrefs.SetString(StorageKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public void Clear()
        {
            _records.Clear();
            PlayerPrefs.DeleteKey(StorageKey);
            PlayerPrefs.Save();
        }
    }
}
#endif
