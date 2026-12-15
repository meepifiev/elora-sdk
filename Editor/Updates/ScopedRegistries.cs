using System.Collections.Generic;
using System.IO;
using Elora.SDK.Services.Json;

namespace Elora.SDK.Editor.Updates
{
    public class ScopedRegistries
    {
        public const string ManifestPath = "Packages/manifest.json";

        private const string RegistriesKey = "scopedRegistries";

        private readonly JsonParser _parser = new JsonParser();
        private readonly JsonWriter _writer = new JsonWriter();
        private readonly JsonLayout _layout = new JsonLayout();

        public bool Add(IReadOnlyList<ModuleRegistry> registries)
        {
            if (registries == null || registries.Count == 0 || File.Exists(ManifestPath) == false)
            {
                return false;
            }

            string manifest = File.ReadAllText(ManifestPath);
            string merged = Merge(manifest, registries);

            if (merged == manifest)
            {
                return false;
            }

            File.WriteAllText(ManifestPath, merged);
            return true;
        }

        public string Merge(string manifestJson, IReadOnlyList<ModuleRegistry> registries)
        {
            if (_parser.Parse(manifestJson) is Dictionary<string, object> root == false)
            {
                return manifestJson;
            }

            List<object> existing = root.TryGetValue(RegistriesKey, out object value) && value is List<object> list ? list : new List<object>();
            bool changed = false;

            foreach (ModuleRegistry registry in registries)
            {
                Dictionary<string, object> entry = Find(existing, registry.Url);

                if (entry == null)
                {
                    existing.Add(new Dictionary<string, object>
                    {
                        { "name", registry.Name },
                        { "url", registry.Url },
                        { "scopes", new List<object>(registry.Scopes) }
                    });
                    changed = true;
                    continue;
                }

                List<object> scopes = entry.TryGetValue("scopes", out object scopeValue) && scopeValue is List<object> scopeList ? scopeList : new List<object>();

                foreach (string scope in registry.Scopes)
                {
                    if (scopes.Contains(scope) == false)
                    {
                        scopes.Add(scope);
                        changed = true;
                    }
                }

                entry["scopes"] = scopes;
            }

            if (changed == false)
            {
                return manifestJson;
            }

            root[RegistriesKey] = existing;
            return _layout.Indent(_writer.Write(root));
        }

        private Dictionary<string, object> Find(List<object> registries, string url)
        {
            foreach (object item in registries)
            {
                if (item is Dictionary<string, object> entry && entry.TryGetValue("url", out object value) && value is string text && Normalize(text) == Normalize(url))
                {
                    return entry;
                }
            }

            return null;
        }

        private string Normalize(string url)
        {
            return url.Trim().TrimEnd('/').ToLowerInvariant();
        }
    }
}
