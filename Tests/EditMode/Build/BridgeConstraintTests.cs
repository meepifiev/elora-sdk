using Elora.SDK.Editor.Build;
using Elora.SDK.Editor.Configuration;
using NUnit.Framework;
using UnityEditor;

namespace Elora.SDK.Tests.Build
{
    public class BridgeConstraintTests
    {
        private readonly PlatformBridgeFilter _filter = new PlatformBridgeFilter();

        [Test]
        public void BridgesHaveNoDefineConstraints()
        {
            foreach (PlatformDescriptor descriptor in new PlatformCatalog().All)
            {
                if (descriptor.IsWeb == false)
                {
                    Assert.IsEmpty(descriptor.BridgePath, descriptor.Name);
                    continue;
                }

                PluginImporter importer = AssetImporter.GetAtPath(descriptor.BridgePath) as PluginImporter;

                Assert.IsNotNull(importer, descriptor.BridgePath);
                CollectionAssert.IsEmpty(importer.DefineConstraints, descriptor.BridgePath);
            }
        }

        [Test]
        public void OnlyTheActivePlatformBridgeIsIncluded()
        {
            Assert.IsTrue(_filter.IsIncluded(PlatformId.YandexGames, PlatformId.YandexGames));
            Assert.IsFalse(_filter.IsIncluded(PlatformId.YouTubePlayables, PlatformId.YandexGames));
            Assert.IsTrue(_filter.IsIncluded(PlatformId.YouTubePlayables, PlatformId.YouTubePlayables));
            Assert.IsFalse(_filter.IsIncluded(PlatformId.Poki, PlatformId.CrazyGames));
            Assert.IsFalse(_filter.IsIncluded(PlatformId.YandexGames, PlatformId.Editor));
            Assert.IsFalse(_filter.IsIncluded(PlatformId.YandexGames, PlatformId.RuStore));
        }
    }
}
