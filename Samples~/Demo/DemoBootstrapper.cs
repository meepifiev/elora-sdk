using System;
using System.Collections.Generic;
using Elora.SDK;
using UnityEngine;

namespace Elora.SDK.Samples.Demo
{
    public class DemoBootstrapper : MonoBehaviour
    {
        private const int MaximumLogLines = 14;
        private const string MoneyKey = "Money";
        private const string RemoveAdsProduct = "remove_ads";
        private const string CoinsProduct = "coins_1000";
        private const string LevelsLeaderboard = "levels";
        private const string DoubleMoneyReward = "double_money";

        private readonly List<string> _log = new List<string>();
        private bool _menuPaused;
        private GUIStyle _labelStyle;
        private GUIStyle _buttonStyle;

        private void Awake()
        {
            EloraSDK.Create();
            EloraSDK.WhenReady(OnReady);
            Log("EloraSDK.Create called, waiting for readiness.");
        }

        private void OnGUI()
        {
            EnsureStyles();
            GUILayout.BeginArea(new Rect(16, 16, 360, Screen.height - 32));
            DrawStatus();
            GUILayout.Space(8);
            DrawButtons();
            GUILayout.EndArea();

            GUILayout.BeginArea(new Rect(392, 16, Screen.width - 408, Screen.height - 32));
            DrawLog();
            GUILayout.EndArea();
        }

        private void OnReady()
        {
            Log("Ready. Platform " + EloraSDK.Platform.Current + ", language " + EloraSDK.Language.Current + ", save " + EloraSDK.Data.LoadState + ".");
            EloraSDK.Language.Changed += OnLanguageChanged;
            EloraSDK.Pause.Changed += OnPauseChanged;
            EloraSDK.Audio.PlatformMuteChanged += OnPlatformMuteChanged;
            EloraSDK.GameEvents.GameReady();
            EloraSDK.GameEvents.GameplayStarted();
            EloraSDK.Payments.RestorePurchases(OnRestoreData);
        }

        private void DrawStatus()
        {
            if (EloraSDK.IsCreated == false)
            {
                GUILayout.Label("SDK is not created.", _labelStyle);
                return;
            }

            GUILayout.Label("Ready: " + EloraSDK.IsReady, _labelStyle);
            GUILayout.Label("Platform: " + EloraSDK.Platform.Current + " · device " + EloraSDK.Device.Type, _labelStyle);
            GUILayout.Label("Language: " + EloraSDK.Language.Current, _labelStyle);
            GUILayout.Label("Save: " + EloraSDK.Data.LoadState + " · dirty " + EloraSDK.Data.IsDirty + " · money " + EloraSDK.Data.GetInt(MoneyKey), _labelStyle);
            GUILayout.Label("Paused: " + EloraSDK.Pause.IsPaused + " · scale " + EloraSDK.Time.Scale + " · volume " + EloraSDK.Audio.Volume + " · muted " + EloraSDK.Audio.IsPlatformMuted, _labelStyle);
            GUILayout.Label("Game events: ready " + EloraSDK.GameEvents.IsGameReady + " · gameplay " + EloraSDK.GameEvents.IsGameplayActive, _labelStyle);
            GUILayout.Label("Remove ads purchased: " + EloraSDK.Payments.IsAlreadyPurchased(RemoveAdsProduct), _labelStyle);
        }

        private void DrawButtons()
        {
            if (EloraSDK.IsCreated == false)
            {
                return;
            }

            if (Button("Show interstitial"))
            {
                EloraSDK.Ads.ShowInterstitial(result => Log("Interstitial: " + result));
            }

            if (Button("Show rewarded"))
            {
                EloraSDK.Ads.ShowRewarded(DoubleMoneyReward, result => Log("Rewarded: " + result));
            }

            if (Button("Buy remove_ads"))
            {
                EloraSDK.Payments.Purchase(RemoveAdsProduct, () => GiveProduct(RemoveAdsProduct), () => Log("Purchase remove_ads failed"));
            }

            if (Button("Buy coins_1000"))
            {
                EloraSDK.Payments.Purchase(CoinsProduct, () => GiveProduct(CoinsProduct), () => Log("Purchase coins_1000 failed"));
            }

            if (Button("Add 100 money"))
            {
                EloraSDK.Data.SetInt(MoneyKey, EloraSDK.Data.GetInt(MoneyKey) + 100);
            }

            if (Button("Save now"))
            {
                EloraSDK.Data.Save(success => Log("Save: " + success));
            }

            if (Button("Submit score 27"))
            {
                EloraSDK.Leaderboards.SetScore(LevelsLeaderboard, 27);
                Log("Score submitted.");
            }

            if (Button("Authorize"))
            {
                EloraSDK.Player.Authorize(success => Log("Authorize: " + success + " · " + EloraSDK.Player.Name));
            }

            if (Button("Request review"))
            {
                EloraSDK.Review.Request(sent => Log("Review: " + sent));
            }

            if (Button("Show game label dialog"))
            {
                EloraSDK.GameLabel.ShowDialog(created => Log("Game label: " + created));
            }

            if (Button(_menuPaused ? "Resume (Menu)" : "Pause (Menu)"))
            {
                ToggleMenuPause();
            }

            if (Button("Switch language"))
            {
                SwitchLanguage();
            }

            if (Button("Time scale 0.3 / 1"))
            {
                EloraSDK.Time.Scale = EloraSDK.Time.Scale < 1f ? 1f : 0.3f;
            }
        }

        private void DrawLog()
        {
            foreach (string line in _log)
            {
                GUILayout.Label(line, _labelStyle);
            }
        }

        private void ToggleMenuPause()
        {
            _menuPaused = _menuPaused == false;
            EloraSDK.Time.Scale = _menuPaused ? 0f : 1f;
            EloraSDK.Audio.Paused = _menuPaused;

            if (_menuPaused)
            {
                EloraSDK.GameEvents.GameplayStopped();
            }
            else
            {
                EloraSDK.GameEvents.GameplayStarted();
            }
        }

        private void SwitchLanguage()
        {
            IReadOnlyList<Language> supported = EloraSDK.Language.Supported;

            if (supported.Count < 2)
            {
                Log("Only one language is supported.");
                return;
            }

            int index = 0;

            for (int candidate = 0; candidate < supported.Count; candidate++)
            {
                if (supported[candidate] == EloraSDK.Language.Current)
                {
                    index = candidate;
                }
            }

            EloraSDK.Language.Set(supported[(index + 1) % supported.Count]);
        }

        private bool Button(string text)
        {
            return GUILayout.Button(text, _buttonStyle, GUILayout.Height(28));
        }

        private void EnsureStyles()
        {
            if (_labelStyle != null)
            {
                return;
            }

            _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14 };
        }

        private void Log(string message)
        {
            _log.Add(DateTime.Now.ToString("HH:mm:ss") + "  " + message);

            while (_log.Count > MaximumLogLines)
            {
                _log.RemoveAt(0);
            }

            Debug.Log("[Demo] " + message);
        }

        private void OnLanguageChanged(Language language)
        {
            Log("Language changed: " + language);
        }

        private void OnRestoreData(IRestoreData restoreData)
        {
            if (restoreData == null)
            {
                Log("Restore is not available.");
                return;
            }

            Log("Purchases: " + restoreData.AllPurchases.Count + ", pending: " + restoreData.PendingProducts.Count);

            foreach (string productId in restoreData.PendingProducts)
            {
                restoreData.RestoreProduct(productId, () => GiveProduct(productId));
            }
        }

        private void GiveProduct(string productId)
        {
            if (productId == CoinsProduct)
            {
                EloraSDK.Data.SetInt(MoneyKey, EloraSDK.Data.GetInt(MoneyKey) + 1000);
            }

            Log("Granted: " + productId);
        }

        private void OnPauseChanged(bool paused)
        {
            Log(paused ? "Paused by " + string.Join(", ", EloraSDK.Pause.Sources) : "Resumed.");
        }

        private void OnPlatformMuteChanged(bool muted)
        {
            Log("Platform mute: " + muted);
        }
    }
}
