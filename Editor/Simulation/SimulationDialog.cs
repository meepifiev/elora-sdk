using System;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Simulation
{
    public class SimulationDialog : VisualElement
    {
        private readonly Label _caption = new Label();
        private readonly Label _title = new Label();
        private readonly Label _detail = new Label();
        private readonly VisualElement _buttons = new VisualElement();
        private readonly VisualElement _failures = new VisualElement();

        public SimulationDialog()
        {
            AddToClassList("elora-dialog");

            VisualElement card = new VisualElement();
            card.AddToClassList("elora-dialog-card");
            Add(card);

            _caption.AddToClassList("elora-dialog-caption");
            _title.AddToClassList("elora-dialog-title");
            _detail.AddToClassList("elora-dialog-detail");
            card.Add(_caption);
            card.Add(_title);
            card.Add(_detail);
            card.Add(_buttons);
            _failures.AddToClassList("elora-dialog-failures");
            card.Add(_failures);
        }

        public void Present(string caption, string title, string detail)
        {
            _caption.text = caption;
            _title.text = title;
            _detail.text = detail;
            _detail.style.display = string.IsNullOrEmpty(detail) ? DisplayStyle.None : DisplayStyle.Flex;
            _buttons.Clear();
            _failures.Clear();
        }

        public void AddButton(string text, Action onClick, bool primary = false, string hint = "")
        {
            Button button = new Button(onClick) { text = text, tooltip = hint };
            button.AddToClassList("elora-dialog-button");
            button.EnableInClassList("elora-dialog-button--primary", primary);
            _buttons.Add(button);
        }

        public void AddFailure(string text, Action onClick)
        {
            Button button = new Button(onClick) { text = text };
            button.AddToClassList("elora-dialog-button");
            button.AddToClassList("elora-dialog-button--failure");
            _failures.Add(button);
        }
    }
}
