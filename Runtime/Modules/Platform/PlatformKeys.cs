namespace Elora.SDK
{
    public class PlatformKeys
    {
        public string Of(PlatformId platform)
        {
            switch (platform)
            {
                case PlatformId.YandexGames:
                    return "yandex";

                case PlatformId.YouTubePlayables:
                    return "youtube";

                case PlatformId.Editor:
                    return "";

                default:
                    return platform.ToString().ToLowerInvariant();
            }
        }
    }
}
