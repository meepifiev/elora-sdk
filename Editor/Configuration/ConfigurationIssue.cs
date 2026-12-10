namespace Elora.SDK.Editor.Configuration
{
    public class ConfigurationIssue
    {
        public ConfigurationIssue(string key, params object[] arguments)
        {
            Key = key;
            Arguments = arguments;
        }

        public string Key { get; }
        public object[] Arguments { get; }
    }
}
