using Elora.SDK.Editor.Configuration;

namespace Elora.SDK.Editor.Toolkit.Data
{
    public class PlatformPresentation
    {
        private const string DefaultMark = "yandex";

        private readonly PlatformCatalog _catalog = new PlatformCatalog();

        public PlatformCatalog Catalog => _catalog;

        public string DisplayName(PlatformId platform)
        {
            PlatformDescriptor descriptor = _catalog.Find(platform);
            return descriptor == null ? "Editor" : descriptor.Name;
        }

        public string PortalMark(PlatformId platform)
        {
            PlatformDescriptor descriptor = _catalog.Find(platform);
            return descriptor == null ? DefaultMark : descriptor.Key;
        }

        public string DescriptionKey(PlatformId platform)
        {
            PlatformDescriptor descriptor = _catalog.Find(platform);
            return descriptor == null ? "platform.editorDescription" : descriptor.DescriptionKey;
        }
    }
}
