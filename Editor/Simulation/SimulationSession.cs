using System;
using System.IO;
using Elora.SDK.Simulation;
using UnityEditor;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Simulation
{
    public class SimulationSession : IDisposable
    {
        private const string StyleSheetPath = "Packages/com.elora.sdk/Editor/Simulation/Simulation.uss";
        private const double RefreshIntervalSeconds = 0.25;

        private readonly GameViewHost _host;
        private readonly SimulationSettings _fallbackSettings = new SimulationSettings();
        private readonly GameViewOverlay _overlay;
        private readonly SimulationRequestPresenter _requests;
        private double _nextRefreshTime;
        private DateTime _settingsWriteTime;
        private bool _overlayAttached;

        public SimulationSession()
        {
            StyleSheet styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath);
            LoadFallbackSettings();
            _host = new GameViewHost(styleSheet);
            _overlay = new GameViewOverlay(this);
            _requests = new SimulationRequestPresenter(this, _host);
            UpdateOverlayAttachment();
            EditorApplication.update += OnEditorUpdate;
        }

        public SimulationSettings Settings => SimulationBridge.ActiveSettings ?? _fallbackSettings;

        public void Dispose()
        {
            EditorApplication.update -= OnEditorUpdate;
            _requests.Dispose();
            _host.Detach(_overlay);
        }

        private void OnEditorUpdate()
        {
            if (EditorApplication.timeSinceStartup < _nextRefreshTime)
            {
                return;
            }

            _nextRefreshTime = EditorApplication.timeSinceStartup + RefreshIntervalSeconds;

            if (File.Exists(SimulationSettings.FilePath) && File.GetLastWriteTimeUtc(SimulationSettings.FilePath) != _settingsWriteTime)
            {
                LoadFallbackSettings();
            }

            UpdateOverlayAttachment();
            _host.Refresh();
            _overlay.Refresh();
        }

        private void LoadFallbackSettings()
        {
            _fallbackSettings.Load();
            _settingsWriteTime = File.Exists(SimulationSettings.FilePath) ? File.GetLastWriteTimeUtc(SimulationSettings.FilePath) : default;
        }

        private void UpdateOverlayAttachment()
        {
            bool visible = Settings.OverlayInGameView;

            if (visible == _overlayAttached)
            {
                return;
            }

            _overlayAttached = visible;

            if (visible)
            {
                _host.Attach(_overlay);
            }
            else
            {
                _host.Detach(_overlay);
            }
        }
    }
}
