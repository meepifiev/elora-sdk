using Elora.SDK.Editor.Toolkit.Components;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Toolkit.Sections
{
    public class AnalyticsSection : ToolkitSection
    {
        private const int CounterWidth = 220;
        private const string CounterProperty = "_yandexMetricaCounter";

        public AnalyticsSection(ToolkitContext context) : base(context)
        {
        }

        public override ToolkitSectionId Id => ToolkitSectionId.Modules;

        public override ToolkitStatus Status => new ToolkitStatus(StatusKind.Information, "", "");

        protected override string TemplateName => "AnalyticsSection";

        protected override void OnRendered()
        {
            SdkConfiguration active = Context.Project.Active;

            if (active == null)
            {
                return;
            }

            FieldRow counter = Require<FieldRow>("analytics-counter");
            counter.Add(CounterField(active));
        }

        private TextField CounterField(SdkConfiguration configuration)
        {
            SerializedObject serialized = new SerializedObject(configuration);
            SerializedProperty property = serialized.FindProperty(CounterProperty);
            TextField field = new TextField { value = property.stringValue };
            field.AddToClassList("elora-field");
            field.AddToClassList(MonospaceFont.ClassName);
            field.style.width = CounterWidth;
            field.RegisterCallback<FocusOutEvent>(_ => ApplyCounter(configuration, serialized, property, field.value));
            field.RegisterCallback<KeyDownEvent>(keyEvent =>
            {
                if (keyEvent.keyCode == KeyCode.Return || keyEvent.keyCode == KeyCode.KeypadEnter)
                {
                    ApplyCounter(configuration, serialized, property, field.value);
                }
            });
            return field;
        }

        private void ApplyCounter(SdkConfiguration configuration, SerializedObject serialized, SerializedProperty property, string value)
        {
            string counter = value == null ? "" : value.Trim();
            serialized.Update();

            if (property.stringValue == counter)
            {
                return;
            }

            property.stringValue = counter;
            serialized.ApplyModifiedProperties();
            Context.Project.Save(configuration);
            Context.Report(StatusKind.Success, "simulation.saved");
        }
    }
}
