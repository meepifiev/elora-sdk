using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elora.SDK.Samples.Examples
{
    public class SaveProgress : MonoBehaviour
    {
        private const string LevelKey = "Level";
        private const string SoundKey = "Sound";
        private const string InventoryKey = "Inventory";

        private void Start()
        {
            EloraSDK.WhenReady(Load);
        }

        public void OnLevelCompleted(int level)
        {
            EloraSDK.Data.SetInt(LevelKey, level + 1);
            EloraSDK.Data.Save(success => Debug.Log("Saved to the cloud: " + success));
        }

        public void OnSoundToggled(bool enabled)
        {
            EloraSDK.Data.SetBool(SoundKey, enabled);
        }

        public void OnItemBought(string itemId)
        {
            Inventory inventory = EloraSDK.Data.GetObject(InventoryKey, new Inventory());
            inventory.Add(itemId);
            EloraSDK.Data.SetObject(InventoryKey, inventory);
        }

        private void Load()
        {
            int level = EloraSDK.Data.GetInt(LevelKey, 1);
            bool sound = EloraSDK.Data.GetBool(SoundKey, true);
            Debug.Log("Level " + level + ", sound " + sound + ", save state " + EloraSDK.Data.LoadState);
        }

        [Serializable]
        public class Inventory
        {
            [SerializeField] private List<string> _items = new List<string>();

            public IReadOnlyList<string> Items => _items;

            public void Add(string itemId)
            {
                _items.Add(itemId);
            }
        }
    }
}
