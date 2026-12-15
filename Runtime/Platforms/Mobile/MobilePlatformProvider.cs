using System;
using Elora.SDK.Providers;
using UnityEngine;

namespace Elora.SDK.Mobile
{
    public abstract class MobilePlatformProvider : IPlatformProvider
    {
        private const float TabletDiagonalInches = 7f;

        public event Action<bool> PauseRequested
        {
            add { }
            remove { }
        }

        public event Action<bool> PlatformMuteChanged
        {
            add { }
            remove { }
        }

        public abstract PlatformId Platform { get; }
        public string AppId => Application.identifier;
        public DeviceType DeviceType { get; private set; } = DeviceType.Mobile;
        public bool SupportsPlatformMute => false;
        public bool IsPlatformMuted => false;

        public void Initialize(Action<ProviderState> onInitialized)
        {
            DeviceType = new ScreenDeviceType(TabletDiagonalInches).Of(Screen.width, Screen.height, Screen.dpi);
            onInitialized(ProviderState.Ready);
        }

        public void ShowContinuePrompt(Action onContinue)
        {
            onContinue?.Invoke();
        }
    }
}
