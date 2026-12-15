using System;
using Elora.SDK.Providers;
using UnityEngine;

namespace Elora.SDK.Mobile
{
    [Serializable]
    [ProviderPlatforms(PlatformId.RuStore)]
    public class DeviceLanguageProvider : ILanguageProvider
    {
        public string LanguageCode { get; private set; } = "";

        public void Initialize(Action<ProviderState> onInitialized)
        {
            LanguageCode = Read();
            onInitialized(ProviderState.Ready);
        }

        private string Read()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (AndroidJavaClass locale = new AndroidJavaClass("java.util.Locale"))
                using (AndroidJavaObject current = locale.CallStatic<AndroidJavaObject>("getDefault"))
                {
                    string code = current.Call<string>("getLanguage");

                    if (string.IsNullOrEmpty(code) == false)
                    {
                        return code;
                    }
                }
            }
            catch (Exception)
            {
            }
#endif
            return new SystemLanguageCodes().Of(Application.systemLanguage);
        }
    }
}
