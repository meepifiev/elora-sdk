using Elora.SDK.Editor.Toolkit.Localization;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Toolkit.Components
{
    public class SectionHeader : VisualElement, ILocalizedElement
    {
        private const string ClassName = "elora-section-header";

        public new class UxmlFactory : UxmlFactory<SectionHeader, UxmlTraits>
        {
        }

        public new class UxmlTraits : VisualElement.UxmlTraits
        {
            private readonly UxmlStringAttributeDescription _titleKey = new UxmlStringAttributeDescription { name = "title-key" };
            private readonly UxmlStringAttributeDescription _descriptionKey = new UxmlStringAttributeDescription { name = "description-key" };

            public override void Init(VisualElement element, IUxmlAttributes attributes, CreationContext context)
            {
                base.Init(element, attributes, context);
                SectionHeader header = (SectionHeader)element;
                header.TitleKey = _titleKey.GetValueFromBag(attributes, context);
                header.DescriptionKey = _descriptionKey.GetValueFromBag(attributes, context);
            }
        }

        private readonly VisualElement _text = new VisualElement();
        private readonly Label _title = new Label();
        private readonly Label _description = new Label();
        private readonly VisualElement _actions = new VisualElement();

        public SectionHeader()
        {
            AddToClassList(ClassName);
            _text.AddToClassList("elora-section-header__text");
            _title.AddToClassList("elora-section-header__title");
            _description.AddToClassList("elora-section-header__description");
            _actions.AddToClassList("elora-section-header__actions");
            _actions.AddToClassList("elora-hstack-8");
            _text.Add(_title);
            _text.Add(_description);
            hierarchy.Add(_text);
            hierarchy.Add(_actions);
        }

        public override VisualElement contentContainer => _actions;

        public string TitleKey { get; set; }

        public string DescriptionKey { get; set; }

        public string Description { get; set; }

        public void ApplyLocalization(ToolkitLocalization localization)
        {
            if (string.IsNullOrEmpty(TitleKey) == false)
            {
                _title.text = localization.Get(TitleKey);
            }

            string description = string.IsNullOrEmpty(DescriptionKey) ? Description : localization.Get(DescriptionKey);
            _description.style.display = string.IsNullOrEmpty(description) ? DisplayStyle.None : DisplayStyle.Flex;
            _description.text = description ?? string.Empty;
        }
    }
}
