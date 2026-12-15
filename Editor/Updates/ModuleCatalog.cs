using System;
using System.Collections.Generic;
using Elora.SDK.Services.Json;
using UnityEditor;
using UnityEngine.Networking;

namespace Elora.SDK.Editor.Updates
{
    public class ModuleCatalog
    {
        public const string CatalogUrl = "https://raw.githubusercontent.com/meepifiev/elora-sdk/main/modules.json";
        public const string LocalPath = "Packages/com.elora.sdk/modules.json";

        private const string UserAgent = "EloraSDK-Toolkit";

        private readonly JsonParser _parser = new JsonParser();

        public void Fetch(Action<ModuleCatalogResult> onDone)
        {
            if (onDone == null)
            {
                throw new ArgumentNullException(nameof(onDone));
            }

            UnityWebRequest request = UnityWebRequest.Get(CatalogUrl);
            request.SetRequestHeader("User-Agent", UserAgent);
            UnityWebRequestAsyncOperation operation = request.SendWebRequest();

            void Poll()
            {
                if (operation.isDone == false)
                {
                    return;
                }

                EditorApplication.update -= Poll;
                ModuleCatalogResult result = request.result == UnityWebRequest.Result.Success
                    ? Parse(request.downloadHandler.text)
                    : Local(request.error);
                request.Dispose();
                onDone(result);
            }

            EditorApplication.update += Poll;
        }

        public ModuleCatalogResult Local(string error)
        {
            if (System.IO.File.Exists(LocalPath) == false)
            {
                return new ModuleCatalogResult(false, error, new List<ModuleDefinition>());
            }

            ModuleCatalogResult local = Parse(System.IO.File.ReadAllText(LocalPath));
            return local.IsSuccess ? local : new ModuleCatalogResult(false, error, new List<ModuleDefinition>());
        }

        public ModuleCatalogResult Parse(string json)
        {
            List<ModuleDefinition> modules = new List<ModuleDefinition>();

            try
            {
                if (_parser.Parse(json) is Dictionary<string, object> root == false || root.TryGetValue("modules", out object list) == false || list is List<object> items == false)
                {
                    return new ModuleCatalogResult(false, "modules.json has no modules list.", modules);
                }

                foreach (object item in items)
                {
                    if (item is Dictionary<string, object> module == false)
                    {
                        continue;
                    }

                    string package = Text(module, "package");

                    if (string.IsNullOrEmpty(package))
                    {
                        continue;
                    }

                    modules.Add(new ModuleDefinition(Text(module, "id"), Text(module, "name"), package, Text(module, "repository"), Text(module, "path"), Text(module, "requires"), Strings(module, "platforms"), Registries(module)));
                }
            }
            catch (FormatException exception)
            {
                return new ModuleCatalogResult(false, exception.Message, modules);
            }

            return new ModuleCatalogResult(true, "", modules);
        }

        public string GitUrl(ModuleDefinition module, string tag)
        {
            string url = "https://github.com/" + module.Repository + ".git";

            if (string.IsNullOrEmpty(module.Path) == false)
            {
                url += "?path=" + module.Path;
            }

            return string.IsNullOrEmpty(tag) ? url : url + "#" + tag;
        }

        private List<ModuleRegistry> Registries(Dictionary<string, object> module)
        {
            List<ModuleRegistry> result = new List<ModuleRegistry>();

            if (module.TryGetValue("registries", out object value) && value is List<object> items)
            {
                foreach (object item in items)
                {
                    if (item is Dictionary<string, object> registry && Text(registry, "url").Length > 0)
                    {
                        result.Add(new ModuleRegistry(Text(registry, "name"), Text(registry, "url"), Strings(registry, "scopes")));
                    }
                }
            }

            return result;
        }

        private string Text(Dictionary<string, object> values, string key)
        {
            return values.TryGetValue(key, out object value) && value is string text ? text : "";
        }

        private List<string> Strings(Dictionary<string, object> values, string key)
        {
            List<string> result = new List<string>();

            if (values.TryGetValue(key, out object value) && value is List<object> items)
            {
                foreach (object item in items)
                {
                    if (item is string text)
                    {
                        result.Add(text);
                    }
                }
            }

            return result;
        }
    }
}
