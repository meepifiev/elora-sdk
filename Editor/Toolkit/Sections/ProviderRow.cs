using System;
using System.Collections.Generic;
using System.Reflection;
using Elora.SDK.Editor.Toolkit.Components;
using Elora.SDK.Editor.Toolkit.Data;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Toolkit.Sections
{
    public class ProviderRow : VisualElement
    {
        private const int DropdownWidth = 280;
        private const string FieldKeyPrefix = "provider.field.";

        private readonly ToolkitContext _context;
        private readonly SdkConfiguration _configuration;
        private readonly ModuleSlot _slot;
        private readonly SerializedObject _serialized;
        private readonly Action _onChanged;

        public ProviderRow(ToolkitContext context, SdkConfiguration configuration, ModuleSlot slot, Action onChanged)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _slot = slot ?? throw new ArgumentNullException(nameof(slot));
            _onChanged = onChanged;
            _serialized = new SerializedObject(configuration);
            AddToClassList("elora-column");
            Build();
        }

        private void Build()
        {
            SerializedProperty property = _serialized.FindProperty(_slot.PropertyName);
            Type currentType = CurrentType();
            IReadOnlyList<Type> providers = _context.Providers.ProvidersFor(_slot.ProviderInterface, _configuration.Platform);
            Dropdown dropdown = new Dropdown();
            dropdown.style.maxWidth = DropdownWidth;
            dropdown.style.flexGrow = 1;
            dropdown.style.flexShrink = 1;
            dropdown.style.minWidth = 0;
            List<string> choices = new List<string>();
            int selected = -1;

            for (int index = 0; index < providers.Count; index++)
            {
                choices.Add(_context.Providers.DisplayName(providers[index]));

                if (providers[index] == currentType)
                {
                    selected = index;
                }
            }

            bool placeholder = selected < 0;

            if (placeholder)
            {
                choices.Insert(0, _context.Providers.DisplayName(currentType));
                selected = 0;
            }

            dropdown.choices = choices;
            dropdown.index = selected;
            dropdown.RegisterValueChangedCallback(_ => ChangeProvider(property, providers, placeholder ? dropdown.index - 1 : dropdown.index));
            FieldRow row = new FieldRow("module.provider", FieldRow.DefaultLabelWidth);
            row.Add(dropdown);
            Add(row);
            List<SerializedProperty> fields = Fields(property);

            if (fields.Count == 0)
            {
                return;
            }

            VisualElement settings = new VisualElement();
            settings.AddToClassList("elora-provider-fields");

            foreach (SerializedProperty field in fields)
            {
                PropertyField propertyField = new PropertyField(field);
                string labelKey = FieldKeyPrefix + field.name.TrimStart('_');

                if (_context.Localization.Contains(labelKey))
                {
                    propertyField.label = _context.Text(labelKey);
                }

                propertyField.RegisterValueChangeCallback(_ => Save());
                settings.Add(propertyField);
            }

            settings.Bind(_serialized);
            Add(settings);
        }

        private Type CurrentType()
        {
            FieldInfo field = typeof(SdkConfiguration).GetField(_slot.PropertyName, BindingFlags.NonPublic | BindingFlags.Instance);
            object provider = field == null ? null : field.GetValue(_configuration);
            return provider == null ? null : provider.GetType();
        }

        private List<SerializedProperty> Fields(SerializedProperty property)
        {
            List<SerializedProperty> fields = new List<SerializedProperty>();

            if (property == null || property.hasVisibleChildren == false)
            {
                return fields;
            }

            SerializedProperty iterator = property.Copy();
            SerializedProperty end = property.GetEndProperty();
            bool enterChildren = true;

            while (iterator.NextVisible(enterChildren) && SerializedProperty.EqualContents(iterator, end) == false)
            {
                enterChildren = false;
                fields.Add(iterator.Copy());
            }

            return fields;
        }

        private void ChangeProvider(SerializedProperty property, IReadOnlyList<Type> providers, int index)
        {
            if (index < 0 || index >= providers.Count || providers[index] == CurrentType())
            {
                return;
            }

            property.managedReferenceValue = Activator.CreateInstance(providers[index]);
            _serialized.ApplyModifiedProperties();
            Save();
            _onChanged?.Invoke();
        }

        private void Save()
        {
            _context.Project.Save(_configuration);
            _context.Project.NotifyChanged();
        }
    }
}
