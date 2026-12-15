using UnityEngine;

namespace Elora.SDK.Mobile
{
    public class SystemLanguageCodes
    {
        public string Of(SystemLanguage language)
        {
            switch (language)
            {
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Portuguese: return "pt";
                case SystemLanguage.German: return "de";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.Italian: return "it";
                case SystemLanguage.Polish: return "pl";
                case SystemLanguage.Ukrainian: return "uk";
                case SystemLanguage.Belarusian: return "be";
                case SystemLanguage.Romanian: return "ro";
                case SystemLanguage.Arabic: return "ar";
                case SystemLanguage.Hebrew: return "he";
                case SystemLanguage.Indonesian: return "id";
                case SystemLanguage.Japanese: return "ja";
                case SystemLanguage.Korean: return "ko";
                case SystemLanguage.Chinese: return "zh";
                case SystemLanguage.ChineseSimplified: return "zh";
                case SystemLanguage.Vietnamese: return "vi";
                case SystemLanguage.Thai: return "th";
                case SystemLanguage.English: return "en";
                default: return "";
            }
        }
    }
}
