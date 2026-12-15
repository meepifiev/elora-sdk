using System.Collections.Generic;

namespace Elora.SDK.Editor.Updates
{
    public class ModuleRegistry
    {
        public ModuleRegistry(string name, string url, IReadOnlyList<string> scopes)
        {
            Name = name;
            Url = url;
            Scopes = scopes;
        }

        public string Name { get; }
        public string Url { get; }
        public IReadOnlyList<string> Scopes { get; }
    }
}
