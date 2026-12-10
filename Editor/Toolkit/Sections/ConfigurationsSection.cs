using Elora.SDK.Editor.Configuration;
using System;
using System.Collections.Generic;
using System.Globalization;
using Elora.SDK.Editor.Toolkit.Components;
using Elora.SDK.Editor.Toolkit.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Toolkit.Sections
{
    public class ConfigurationsSection : ToolkitSection
    {
        private const float MinimumSeconds = 0f;
        private const float PlatformColumn = 3f;
        private const float StateColumn = 2f;
        private const float DefineColumn = 4f;
        private const float ActionColumn = 1.5f;

        private readonly LogLevel[] _logLevels = { LogLevel.None, LogLevel.Errors, LogLevel.ErrorsAndWarnings, LogLevel.All };

        public ConfigurationsSection(ToolkitContext context) : base(context)
        {
        }

        public override ToolkitSectionId Id => ToolkitSectionId.Configurations;

        public override ToolkitStatus Status => new ToolkitStatus(StatusKind.Information, "", "");

        protected override string TemplateName => "ConfigurationsSection";

        protected override void OnRendered()
        {
            ToolkitButton newConfiguration = Require<ToolkitButton>("new-configuration");
            newConfiguration.clicked += OnNewConfigurationClicked;
            newConfiguration.SetEnabled(Context.Project.Configurations.Count < Context.Platforms.Catalog.All.Count);
            BuildTable(Require<VisualElement>("configurations"));
            BindGeneralSettings();
            Require<VisualElement>("pause-settings").Add(CreatePauseCard());
        }

        private void BuildTable(VisualElement container)
        {
            IReadOnlyList<SdkConfiguration> configurations = Context.Project.Configurations;

            if (configurations.Count == 0)
            {
                EmptyState empty = new EmptyState
                {
                    TitleKey = "configurations.emptyTitle",
                    IconName = "configurations"
                };
                empty.Add(CreateButton("configurations.newConfiguration", ToolkitButton.SecondaryVariant, OnNewConfigurationClicked));
                container.Add(empty);
                return;
            }

            VisualElement table = new VisualElement();
            table.AddToClassList("elora-table");
            VisualElement head = TableRow(true);
            head.Add(Cell(PlatformColumn, Localized("configurations.columnPlatform", "elora-table__heading")));
            head.Add(Cell(StateColumn, Localized("configurations.columnState", "elora-table__heading")));
            head.Add(Cell(DefineColumn, Localized("configurations.defineSymbol", "elora-table__heading")));
            head.Add(Cell(ActionColumn, new VisualElement()));
            table.Add(head);

            foreach (SdkConfiguration configuration in configurations)
            {
                table.Add(CreateRow(configuration));
            }

            container.Add(table);
        }

        private VisualElement CreateRow(SdkConfiguration configuration)
        {
            bool active = Context.Project.Active == configuration;
            VisualElement row = TableRow(false);
            VisualElement platform = Row(10);
            platform.Add(new PortalMark(Context.Platforms.PortalMark(configuration.Platform), 20));
            platform.Add(TextLabel(configuration.DisplayName, "elora-table__text"));
            row.Add(Cell(PlatformColumn, platform));
            row.Add(Cell(StateColumn, Localized(active ? "badge.active" : "badge.inactive", active ? "elora-table__text" : "elora-text--secondary")));
            VisualElement define = Row(4);
            define.Add(TextLabel(string.IsNullOrEmpty(configuration.DefineSymbol) ? "-" : configuration.DefineSymbol, "elora-table__text", MonospaceFont.ClassName));
            IconButton copy = new IconButton("copy", 22);
            copy.clicked += () => CopyDefineSymbol(configuration.DefineSymbol);
            define.Add(copy);
            row.Add(Cell(DefineColumn, define));
            ToolkitButton open = CreateButton("configurations.open", ToolkitButton.LinkVariant, () => OpenConfiguration(configuration));
            open.TrailingIconName = "arrow-right";
            row.Add(Cell(ActionColumn, open));
            return row;
        }

        private VisualElement TableRow(bool head)
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("elora-table__row");
            row.EnableInClassList("elora-table__row--head", head);
            return row;
        }

        private VisualElement Cell(float grow, VisualElement content)
        {
            VisualElement cell = new VisualElement();
            cell.AddToClassList("elora-table__cell");
            cell.style.flexGrow = grow;
            cell.style.flexBasis = 0f;
            cell.style.flexShrink = 1;
            cell.style.minWidth = 0;
            cell.Add(content);
            return cell;
        }

        private ToolkitButton CreateButton(string textKey, string variant, Action onClick)
        {
            ToolkitButton button = new ToolkitButton(textKey, variant);
            button.clicked += onClick;
            return button;
        }

        private void BindGeneralSettings()
        {
            EloraSDKSettings settings = Context.Project.Settings;
            NumberFieldWithUnit timeout = Require<NumberFieldWithUnit>("initialization-timeout");
            NumberFieldWithUnit autosave = Require<NumberFieldWithUnit>("autosave-delay");
            Dropdown logging = Require<Dropdown>("logging-level");

            timeout.Value = settings.InitializationTimeoutSeconds.ToString(CultureInfo.InvariantCulture);
            autosave.Value = settings.AutosaveDelaySeconds.ToString(CultureInfo.InvariantCulture);
            timeout.Input.RegisterValueChangedCallback(changeEvent => ApplySeconds(changeEvent.newValue, timeout, seconds => settings.InitializationTimeoutSeconds = seconds));
            autosave.Input.RegisterValueChangedCallback(changeEvent => ApplySeconds(changeEvent.newValue, autosave, seconds => settings.AutosaveDelaySeconds = seconds));

            logging.choices = new List<string>(Context.Localization.GetList("configurations.loggingLevels"));
            logging.index = Array.IndexOf(_logLevels, settings.LogLevel);
            logging.RegisterValueChangedCallback(_ => ApplyLogLevel(logging.index));
        }

        private VisualElement CreatePauseCard()
        {
            EloraSDKSettings settings = Context.Project.Settings;
            Card card = new Card { TitleKey = "pause.whilePaused" };
            card.Add(PauseEffect("pause.timeScale", settings.PauseTimeScale, value => settings.PauseTimeScale = value));
            card.Add(PauseEffect("pause.audio", settings.PauseAudio, value => settings.PauseAudio = value));
            card.Add(PauseEffect("pause.rendering", settings.PauseRendering, value => settings.PauseRendering = value));
            card.Add(PauseEffect("pause.input", settings.BlockInputOnPause, value => settings.BlockInputOnPause = value));
            card.Add(PauseEffect("pause.eventSystem", settings.DisableEventSystemOnPause, value => settings.DisableEventSystemOnPause = value));
            card.Add(PauseEffect("pause.cursor", settings.ShowCursorOnPause, value => settings.ShowCursorOnPause = value));
            return card;
        }

        private VisualElement PauseEffect(string labelKey, bool value, Action<bool> assign)
        {
            FieldRow row = new FieldRow(labelKey, FieldRow.DefaultLabelWidth);
            SwitchToggle toggle = new SwitchToggle(value);
            toggle.ValueChanged += changed => Context.Project.Modify(Context.Project.Settings, "Change pause settings", () => assign(changed));
            row.Add(toggle);
            return row;
        }

        private void ApplySeconds(string text, NumberFieldWithUnit field, Action<float> assign)
        {
            bool valid = float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds) && seconds >= MinimumSeconds;
            field.Error = valid == false;

            if (valid == false)
            {
                return;
            }

            Context.Project.Modify(Context.Project.Settings, "Change Elora SDK settings", () => assign(seconds));
        }

        private void ApplyLogLevel(int index)
        {
            if (index < 0 || index >= _logLevels.Length)
            {
                return;
            }

            EloraSDKSettings settings = Context.Project.Settings;
            Context.Project.Modify(settings, "Change Elora SDK logging level", () => settings.LogLevel = _logLevels[index]);
        }

        private void OnNewConfigurationClicked()
        {
            GenericMenu menu = new GenericMenu();
            foreach (PlatformDescriptor descriptor in Context.Platforms.Catalog.All)
            {
                AddPlatformItem(menu, descriptor.Platform);
            }

            menu.ShowAsContext();
        }

        private void AddPlatformItem(GenericMenu menu, PlatformId platform)
        {
            GUIContent content = new GUIContent(Context.Platforms.DisplayName(platform));

            if (Context.Project.Find(platform) != null)
            {
                menu.AddDisabledItem(content);
                return;
            }

            menu.AddItem(content, false, () => CreateConfiguration(platform));
        }

        private void CreateConfiguration(PlatformId platform)
        {
            SdkConfiguration configuration = Context.Project.Create(platform);
            Context.Report(StatusKind.Success, "configurations.created", configuration.DisplayName);
            OpenConfiguration(configuration);
        }

        private void OpenConfiguration(SdkConfiguration configuration)
        {
            Context.SelectedConfiguration = configuration;
            NavigateTo(ToolkitSectionId.ConfigurationDetails);
        }

        private void CopyDefineSymbol(string defineSymbol)
        {
            EditorGUIUtility.systemCopyBuffer = defineSymbol;
            Context.Report(StatusKind.Information, "configurations.copied", defineSymbol);
        }
    }
}
