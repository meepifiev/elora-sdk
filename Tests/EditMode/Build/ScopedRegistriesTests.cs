using System.Collections.Generic;
using Elora.SDK.Editor.Updates;
using Elora.SDK.Services.Json;
using NUnit.Framework;

namespace Elora.SDK.Tests.Build
{
    public class ScopedRegistriesTests
    {
        private const string Manifest = "{\n  \"dependencies\": {\n    \"com.elora.sdk\": \"https://github.com/meepifiev/elora-sdk.git\",\n    \"com.unity.ugui\": \"1.0.0\"\n  }\n}\n";
        private const string Catalog = "{\"modules\":[{\"id\":\"rustore\",\"name\":\"RuStore\",\"package\":\"com.elora.sdk.rustore\",\"repository\":\"meepifiev/elora-sdk-rustore\",\"registries\":[{\"name\":\"RuStore Nexus\",\"url\":\"https://nexus.example/repository/\",\"scopes\":[\"ru.rustore\"]},{\"name\":\"No address\",\"scopes\":[\"com.example\"]}]}]}";

        private readonly ScopedRegistries _registries = new ScopedRegistries();
        private readonly JsonParser _parser = new JsonParser();

        [Test]
        public void ModuleRegistriesAreReadFromTheCatalog()
        {
            ModuleDefinition module = new ModuleCatalog().Parse(Catalog).Modules[0];

            Assert.AreEqual(1, module.Registries.Count);
            Assert.AreEqual("RuStore Nexus", module.Registries[0].Name);
            Assert.AreEqual("https://nexus.example/repository/", module.Registries[0].Url);
            CollectionAssert.AreEqual(new[] { "ru.rustore" }, module.Registries[0].Scopes);
        }

        [Test]
        public void MissingRegistryIsAddedAndDependenciesStay()
        {
            string merged = _registries.Merge(Manifest, new[] { Registry("https://nexus.example/repository/", "ru.rustore") });
            Dictionary<string, object> root = (Dictionary<string, object>)_parser.Parse(merged);
            Dictionary<string, object> registry = (Dictionary<string, object>)((List<object>)root["scopedRegistries"])[0];

            Assert.AreEqual("https://nexus.example/repository/", registry["url"]);
            CollectionAssert.AreEqual(new[] { "ru.rustore" }, (List<object>)registry["scopes"]);
            Assert.AreEqual("1.0.0", ((Dictionary<string, object>)root["dependencies"])["com.unity.ugui"]);
            StringAssert.Contains("\n  \"dependencies\": {\n    \"com.elora.sdk\": \"https://github.com/meepifiev/elora-sdk.git\",", merged);
        }

        [Test]
        public void ScopesJoinTheRegistryThatIsAlreadyThere()
        {
            string first = _registries.Merge(Manifest, new[] { Registry("https://package.openupm.com", "com.yandex") });
            string second = _registries.Merge(first, new[] { Registry("https://package.openupm.com/", "com.yandex", "com.google.external-dependency-manager") });
            Dictionary<string, object> root = (Dictionary<string, object>)_parser.Parse(second);
            List<object> registries = (List<object>)root["scopedRegistries"];

            Assert.AreEqual(1, registries.Count);
            CollectionAssert.AreEqual(new[] { "com.yandex", "com.google.external-dependency-manager" }, (List<object>)((Dictionary<string, object>)registries[0])["scopes"]);
        }

        [Test]
        public void ManifestIsUntouchedWhenNothingIsMissing()
        {
            ModuleRegistry registry = Registry("https://package.openupm.com", "com.yandex");
            string merged = _registries.Merge(Manifest, new[] { registry });

            Assert.AreSame(merged, _registries.Merge(merged, new[] { registry }));
            Assert.AreSame(Manifest, _registries.Merge(Manifest, new ModuleRegistry[0]));
        }

        private ModuleRegistry Registry(string url, params string[] scopes)
        {
            return new ModuleRegistry("Registry", url, scopes);
        }
    }
}
