using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Elora.SDK.Editor.Build;
using Elora.SDK.Editor.Configuration;
using Elora.SDK.Editor.Toolkit.Components;
using UnityEditor;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Toolkit.Sections
{
    public class BuildSection : ToolkitSection
    {
        private const int RecentBuildCount = 5;
        private const int BuildSettingsTab = 0;
        private const int RowPortalSize = 22;
        private const int ActionSize = 26;
        private const float AsideWidth = 306f;
        private const float ColumnGap = 12f;
        private const float MinimumMainWidth = 460f;
        private const float CompactBuildsWidth = 640f;
        private const string CellPrefix = "elora-build-history__cell--";

        private readonly SdkBuildService _builds = new SdkBuildService();
        private readonly PlayerSettingsPresetService _presets = new PlayerSettingsPresetService();
        private int _tab = BuildSettingsTab;
        private bool _advanced;
        private BuildResult _lastResult;

        public BuildSection(ToolkitContext context) : base(context)
        {
        }

        public override ToolkitSectionId Id => ToolkitSectionId.Build;

        public override ToolkitStatus Status => new ToolkitStatus(StatusKind.Information, "", "");

        protected override string TemplateName => "BuildSection";

        private EloraSDKEditorSettings Settings => EloraSDKEditorSettings.instance;

        protected override void OnRendered()
        {
            VisualElement body = Require<VisualElement>("build-body");
            VisualElement main = Column(12);
            main.AddToClassList("elora-build__main");
            SdkConfiguration active = Context.Project.Active;
            main.Add(CreateChecksCard("build.preChecks", _builds.PreChecks(active)));
            main.Add(CreateRecentBuilds());

            if (_lastResult != null && _lastResult.PostChecks.Count > 0)
            {
                main.Add(CreateChecksCard("build.postChecks", new List<BuildCheck>(_lastResult.PostChecks)));
            }

            if (_lastResult != null && _lastResult.IsSuccess == false)
            {
                main.Add(new InlineMessage { Variant = InlineMessage.ErrorVariant, Text = FailureText(_lastResult) });
            }

            body.Add(main);

            VisualElement aside = CreateAside();
            body.Add(aside);
            body.RegisterCallback<GeometryChangedEvent>(geometryEvent => ArrangeColumns(body, main, aside));
        }

        private void ArrangeColumns(VisualElement body, VisualElement main, VisualElement aside)
        {
            bool stacked = body.resolvedStyle.width < MinimumMainWidth + ColumnGap + AsideWidth;
            FlexDirection direction = stacked ? FlexDirection.Column : FlexDirection.Row;
            body.style.flexDirection = direction;
            main.style.flexBasis = stacked ? new StyleLength(StyleKeyword.Auto) : new StyleLength(0f);
            main.style.flexGrow = stacked ? 0 : 1;
            aside.style.width = stacked ? new StyleLength(StyleKeyword.Auto) : new StyleLength(AsideWidth);
            aside.style.marginLeft = stacked ? 0 : ColumnGap;
            aside.style.marginTop = stacked ? ColumnGap : 0;
        }

        private VisualElement CreateRecentBuilds()
        {
            Card card = new Card { TitleKey = "build.recentBuilds", Spacing = 0 };
            card.AddToClassList("elora-build-history");

            IReadOnlyList<BuildRecord> records = BuildHistory.instance.Records;

            if (records.Count == 0)
            {
                card.Add(Localized("build.noBuilds", "elora-text--secondary", "elora-build-history__empty"));
                return card;
            }

            ToolkitButton clear = Button("build.clearHistory", ToolkitButton.GhostVariant, "delete", ClearHistory);
            clear.Compact = true;
            clear.tooltip = Context.Text("build.clearHistoryHint");
            card.Header.Add(clear);

            VisualElement head = BuildRow("elora-build-history__head");
            head.Add(Cell("name", Localized("build.columnName", "elora-build-history__heading")));
            head.Add(Cell("platform", Localized("build.columnPlatform", "elora-build-history__heading")));
            head.Add(Cell("size", Localized("build.columnSize", "elora-build-history__heading")));
            head.Add(Cell("status", Localized("build.columnStatus", "elora-build-history__heading")));
            head.Add(Cell("date", Localized("build.columnDate", "elora-build-history__heading")));
            head.Add(Cell("action", new VisualElement()));
            card.Add(head);

            card.RegisterCallback<GeometryChangedEvent>(geometryEvent => card.EnableInClassList("elora-build-history--compact", geometryEvent.newRect.width < CompactBuildsWidth));
            int count = Math.Min(RecentBuildCount, records.Count);

            for (int index = 0; index < count; index++)
            {
                card.Add(RecordRow(records[index], index == 0));
            }

            return card;
        }

        private void ClearHistory()
        {
            if (Context.Confirm("build.clearHistoryTitle", "build.clearHistoryHint", "build.clearHistory") == false)
            {
                return;
            }

            BuildHistory.instance.Clear();
            Render();
        }

        private VisualElement RecordRow(BuildRecord record, bool first)
        {
            VisualElement row = BuildRow("elora-build-history__row");
            row.EnableInClassList("elora-build-history__row--first", first);

            Label name = TextLabel(record.Name, "elora-build-history__text");
            name.tooltip = record.Path;
            row.Add(Cell("name", name));

            VisualElement platform = Row(9);
            platform.Add(new PortalMark(Context.Platforms.PortalMark(record.Platform), RowPortalSize));
            platform.Add(TextLabel(Context.Platforms.DisplayName(record.Platform), "elora-build-history__text"));
            row.Add(Cell("platform", platform));

            string size = record.IsSuccess ? Context.Text("build.size", (record.Bytes / SdkBuildService.BytesPerMegabyte).ToString("0.0", CultureInfo.InvariantCulture)) : "-";
            row.Add(Cell("size", TextLabel(size, "elora-build-history__text", "elora-text--secondary")));

            VisualElement status = Row(7);
            VisualElement dot = new VisualElement();
            dot.AddToClassList("elora-build-history__dot");
            dot.AddToClassList(record.IsSuccess ? "elora-build-history__dot--success" : "elora-build-history__dot--error");
            status.Add(dot);
            status.Add(Localized(record.IsSuccess ? "build.statusSuccess" : "build.statusFailed", "elora-build-history__text"));
            row.Add(Cell("status", status));

            row.Add(Cell("date", TextLabel(FormatTime(record.Time), "elora-build-history__text", "elora-text--secondary")));

            IconButton reveal = new IconButton("folder", ActionSize) { Variant = IconButton.GhostVariant, tooltip = Context.Text("build.reveal") };
            reveal.clicked += () => EditorUtility.RevealInFinder(record.Path);
            reveal.SetEnabled(File.Exists(record.Path) || Directory.Exists(record.Path));
            row.Add(Cell("action", reveal));
            return row;
        }

        private VisualElement BuildRow(string className)
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("elora-build-history__line");
            row.AddToClassList(className);
            return row;
        }

        private VisualElement Cell(string column, VisualElement content)
        {
            VisualElement cell = new VisualElement();
            cell.AddToClassList("elora-build-history__cell");
            cell.AddToClassList(CellPrefix + column);
            cell.Add(content);
            return cell;
        }

        private string FormatTime(DateTime time)
        {
            string clock = time.ToString("HH:mm", CultureInfo.InvariantCulture);
            DateTime today = DateTime.Today;

            if (time.Date == today)
            {
                return Context.Text("build.today", clock);
            }

            if (time.Date == today.AddDays(-1))
            {
                return Context.Text("build.yesterday", clock);
            }

            return time.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) + ", " + clock;
        }

        private VisualElement CreateChecksCard(string titleKey, List<BuildCheck> checks)
        {
            int passed = checks.FindAll(check => check.Passed).Count;
            Card card = new Card { TitleKey = titleKey, Spacing = 8 };
            card.Header.Add(new Badge { Text = passed + " / " + checks.Count, Variant = passed == checks.Count ? Badge.SuccessVariant : Badge.ErrorVariant });

            foreach (BuildCheck check in checks)
            {
                card.Add(new CheckRow { Text = Context.Text(check.Key, check.Arguments), State = check.Passed ? CheckRow.PassState : CheckRow.FailState });
            }

            return card;
        }

        private string FailureText(BuildResult result)
        {
            if (string.IsNullOrEmpty(result.Error) == false)
            {
                return result.Error;
            }

            foreach (BuildCheck check in result.PostChecks)
            {
                if (check.Passed == false)
                {
                    return Context.Text(check.Key, check.Arguments);
                }
            }

            return Context.Text("build.statusFailed");
        }

        private VisualElement CreateAside()
        {
            VisualElement aside = new VisualElement();
            aside.AddToClassList("elora-build-aside");
            SdkConfiguration active = Context.Project.Active;

            if (active == null)
            {
                aside.Add(Localized("build.noTarget", "elora-build-aside__note"));
                aside.Add(Button("build.createConfiguration", ToolkitButton.SecondaryVariant, "plus", () => NavigateTo(ToolkitSectionId.Configurations)));
                return aside;
            }

            SegmentedControl tabs = new SegmentedControl { ChoicesKey = "build.tabs" };
            tabs.AddToClassList("elora-build-tabs");
            tabs.SetChoices(Context.Localization.GetList("build.tabs"));
            tabs.Index = _tab;
            tabs.IndexChanged += index =>
            {
                _tab = index;
                Render();
            };
            aside.Add(tabs);

            if (_tab == BuildSettingsTab)
            {
                AddBuildSettings(aside, active);
            }
            else
            {
                AddPlayerSettings(aside, active);
            }

            aside.Add(Spacer());

            ToolkitButton advanced = Button("build.advanced", ToolkitButton.SecondaryVariant, "", () => OpenAdvanced(active));
            advanced.AddToClassList("elora-build-aside__advanced");
            advanced.TrailingIconName = _tab == BuildSettingsTab && _advanced ? "chevron-down" : "chevron-right";
            aside.Add(advanced);

            List<BuildCheck> checks = _builds.PreChecks(active);
            BuildCheck failed = checks.Find(check => check.Passed == false);
            ToolkitButton build = Button("build.buildProject", ToolkitButton.PrimaryVariant, "build", () => RunBuild(active));
            build.AddToClassList("elora-build-aside__build");
            build.SetEnabled(failed == null);

            if (failed != null)
            {
                build.tooltip = Context.Text(failed.Key, failed.Arguments);
            }

            aside.Add(build);
            return aside;
        }

        private void AddBuildSettings(VisualElement aside, SdkConfiguration active)
        {
            PlayerSettingsPreset preset = active.PlayerSettings;
            VisualElement platform = Column(9);
            platform.Add(Localized("build.platformConfiguration", "elora-build-aside__title"));
            bool web = _builds.TargetOf(active) == BuildTarget.WebGL;
            platform.Add(AsideField("build.buildTarget", ReadOnlyBox(web ? "WebGL" : "Android")));

            if (web == false)
            {
                aside.Add(platform);
                AddOutputSettings(aside, active, false);
                return;
            }

            WebCompression compression = preset.ApplyCompression ? preset.Compression : _presets.CurrentCompression();
            bool compressionInvalid = active.Platform == PlatformId.YouTubePlayables && compression != WebCompression.Disabled;
            platform.Add(AsideField("build.compression", EnumDropdown(compression, compressionInvalid, value => ChangePreset(active, () =>
            {
                preset.Compression = value;
                preset.ApplyCompression = true;
            }))));
            aside.Add(platform);

            VisualElement checks = new VisualElement();
            checks.AddToClassList("elora-column");
            checks.Add(CheckLine("Name Files As Hashes", preset.ApplyNameFilesAsHashes ? preset.NameFilesAsHashes : PlayerSettings.WebGL.nameFilesAsHashes, value => ChangePreset(active, () =>
            {
                preset.NameFilesAsHashes = value;
                preset.ApplyNameFilesAsHashes = true;
            })));
            checks.Add(CheckLine("Data Caching", preset.ApplyDataCaching ? preset.DataCaching : PlayerSettings.WebGL.dataCaching, value => ChangePreset(active, () =>
            {
                preset.DataCaching = value;
                preset.ApplyDataCaching = true;
            })));
            checks.Add(CheckLine("Decompression Fallback", preset.ApplyDecompressionFallback ? preset.DecompressionFallback : PlayerSettings.WebGL.decompressionFallback, value => ChangePreset(active, () =>
            {
                preset.DecompressionFallback = value;
                preset.ApplyDecompressionFallback = true;
            })));
            aside.Add(checks);
            AddOutputSettings(aside, active, true);
        }

        private void AddOutputSettings(VisualElement aside, SdkConfiguration active, bool web)
        {
            VisualElement separator = new VisualElement();
            separator.AddToClassList("elora-build-aside__separator");
            aside.Add(separator);
            aside.Add(Localized("build.outputSettings", "elora-build-aside__title"));

            VisualElement folder = Column(8);
            folder.Add(Localized("build.buildFolder", "elora-build-aside__label"));
            VisualElement folderLine = Row(8);
            folderLine.style.flexWrap = Wrap.NoWrap;
            folderLine.Add(TextInput(Settings.BuildPath, value => Settings.BuildPath = value));
            IconButton browse = new IconButton("folder", IconButton.DefaultSize) { Variant = IconButton.GhostVariant, tooltip = Context.Text("build.browse") };
            browse.clicked += Browse;
            folderLine.Add(browse);
            folder.Add(folderLine);
            VisualElement folderActions = Row(8);
            folderActions.Add(Button("build.openOutput", ToolkitButton.SecondaryVariant, "", OpenBuildFolder));
            folderActions.Add(Button("build.reset", ToolkitButton.GhostVariant, "", () => ChangeSettings(() => Settings.BuildPath = "")));
            folder.Add(folderActions);
            aside.Add(folder);

            VisualElement name = Column(8);
            name.Add(Localized("build.buildFileName", "elora-build-aside__label"));
            VisualElement nameLine = Row(8);
            nameLine.style.flexWrap = Wrap.NoWrap;
            TextField nameField = TextInput(Settings.BuildNamePattern, value => Settings.BuildNamePattern = value);
            nameField.tooltip = _builds.ResolveName(Settings, active, Settings.BuildNumber + 1);
            nameLine.Add(nameField);

            if (web)
            {
                Dropdown output = new Dropdown();
                output.AddToClassList("elora-build-aside__output");
                output.choices = new List<string>(Context.Localization.GetList("build.outputs"));
                output.index = (int)Settings.BuildOutput;
                output.RegisterValueChangedCallback(changeEvent => ChangeSettings(() => Settings.BuildOutput = (BuildOutput)output.index));
                nameLine.Add(output);
            }

            name.Add(nameLine);
            string extension = web ? (Settings.BuildOutput == BuildOutput.Zip ? ".zip" : "") : (EditorUserBuildSettings.buildAppBundle ? ".aab" : ".apk");
            string outputPath = Path.Combine(Settings.BuildPath, _builds.ResolveName(Settings, active, Settings.BuildNumber + 1)) + extension;
            Label outputLabel = TextLabel(outputPath, "elora-build-aside__output-path", MonospaceFont.ClassName);
            outputLabel.tooltip = outputPath;
            name.Add(outputLabel);
            aside.Add(name);

            if (_advanced)
            {
                aside.Add(CreateAdvancedSettings());
            }
        }

        private VisualElement CreateAdvancedSettings()
        {
            VisualElement advanced = Column(4);
            Checkbox development = new Checkbox(Context.Text("build.development"), Settings.DevelopmentBuild);
            development.AddToClassList("elora-build-aside__check");
            development.ValueChanged += value => ChangeSettings(() => Settings.DevelopmentBuild = value);
            advanced.Add(development);

            Checkbox openFolder = new Checkbox(Context.Text("build.openFolder"), Settings.OpenFolderAfterBuild);
            openFolder.AddToClassList("elora-build-aside__check");
            openFolder.ValueChanged += value => ChangeSettings(() => Settings.OpenFolderAfterBuild = value);
            advanced.Add(openFolder);

            NumberFieldWithUnit number = new NumberFieldWithUnit { Width = 100 };
            number.Value = Settings.BuildNumber.ToString(CultureInfo.InvariantCulture);
            number.Input.RegisterCallback<FocusOutEvent>(focusEvent =>
            {
                bool valid = int.TryParse(number.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value >= 0;
                number.Error = valid == false;

                if (valid && value != Settings.BuildNumber)
                {
                    ChangeSettings(() => Settings.BuildNumber = value);
                }
            });
            VisualElement numberLine = Row(8);
            numberLine.Add(number);
            numberLine.Add(TextLabel("→ " + (Settings.BuildNumber + 1).ToString(CultureInfo.InvariantCulture), "elora-text--secondary"));
            VisualElement numberRow = Row(10);
            numberRow.style.flexWrap = Wrap.NoWrap;
            numberRow.Add(Localized("build.number", "elora-build-aside__label", "elora-build-aside__field-label"));
            numberRow.Add(numberLine);
            advanced.Add(numberRow);
            return advanced;
        }

        private void AddPlayerSettings(VisualElement aside, SdkConfiguration active)
        {
            PlayerSettingsPreset preset = active.PlayerSettings;
            VisualElement product = Column(9);
            product.Add(Localized("build.productSettings", "elora-build-aside__title"));
            product.Add(AsideField("build.productName", PlayerInput(PlayerSettings.productName, value => PlayerSettings.productName = value)));
            product.Add(AsideField("build.companyName", PlayerInput(PlayerSettings.companyName, value => PlayerSettings.companyName = value)));
            product.Add(AsideField("build.version", PlayerInput(PlayerSettings.bundleVersion, value => PlayerSettings.bundleVersion = value)));
            aside.Add(product);

            if (_builds.TargetOf(active) != BuildTarget.WebGL)
            {
                return;
            }

            VisualElement runtime = Column(9);
            runtime.Add(Localized("build.runtimeSettings", "elora-build-aside__title"));
            StrippingLevel stripping = preset.ApplyStripping ? preset.Stripping : _presets.CurrentStripping();
            runtime.Add(AsideField("build.stripping", EnumDropdown(stripping, false, value => ChangePreset(active, () =>
            {
                preset.Stripping = value;
                preset.ApplyStripping = true;
            }))));
            ExceptionSupport exceptions = preset.ApplyExceptions ? preset.Exceptions : _presets.CurrentExceptions();
            runtime.Add(AsideField("build.exceptions", EnumDropdown(exceptions, false, value => ChangePreset(active, () =>
            {
                preset.Exceptions = value;
                preset.ApplyExceptions = true;
            }))));
            DebugSymbolMode symbols = preset.ApplyDebugSymbols ? preset.DebugSymbols : _presets.CurrentDebugSymbols();
            runtime.Add(AsideField("build.debugSymbols", EnumDropdown(symbols, false, value => ChangePreset(active, () =>
            {
                preset.DebugSymbols = value;
                preset.ApplyDebugSymbols = true;
            }))));
            aside.Add(runtime);

            VisualElement checks = new VisualElement();
            checks.AddToClassList("elora-column");
            checks.Add(CheckLine("Run In Background", preset.ApplyRunInBackground ? preset.RunInBackground : PlayerSettings.runInBackground, value => ChangePreset(active, () =>
            {
                preset.RunInBackground = value;
                preset.ApplyRunInBackground = true;
            })));
            aside.Add(checks);
        }

        private VisualElement AsideField(string labelKey, VisualElement control)
        {
            VisualElement row = Row(10);
            row.style.flexWrap = Wrap.NoWrap;
            row.Add(Localized(labelKey, "elora-build-aside__label", "elora-build-aside__field-label"));
            Fill(control);
            row.Add(control);
            return row;
        }

        private VisualElement ReadOnlyBox(string text)
        {
            VisualElement box = new VisualElement();
            box.AddToClassList("elora-field-box");
            box.AddToClassList("elora-read-only");
            box.Add(TextLabel(text, "elora-read-only__text"));
            return box;
        }

        private Dropdown EnumDropdown<T>(T value, bool error, Action<T> change) where T : Enum
        {
            Dropdown dropdown = new Dropdown { Error = error };
            dropdown.choices = new List<string>(Enum.GetNames(typeof(T)));
            dropdown.index = Convert.ToInt32(value);
            dropdown.RegisterValueChangedCallback(changeEvent =>
            {
                if (dropdown.index >= 0)
                {
                    change((T)Enum.ToObject(typeof(T), dropdown.index));
                }
            });
            return dropdown;
        }

        private VisualElement CheckLine(string text, bool value, Action<bool> change)
        {
            Checkbox checkbox = new Checkbox(text, value);
            checkbox.AddToClassList("elora-build-aside__check");
            checkbox.ValueChanged += change;
            return checkbox;
        }

        private TextField TextInput(string value, Action<string> assign)
        {
            TextField field = new TextField { value = value };
            field.AddToClassList("elora-field");
            Fill(field);
            field.RegisterCallback<FocusOutEvent>(focusEvent => ChangeSettings(() => assign(field.value)));
            return field;
        }

        private void Fill(VisualElement control)
        {
            control.style.flexGrow = 1;
            control.style.flexShrink = 1;
            control.style.flexBasis = 0;
            control.style.minWidth = 0;
        }

        private TextField PlayerInput(string value, Action<string> assign)
        {
            TextField field = new TextField { value = value };
            field.AddToClassList("elora-field");
            field.RegisterCallback<FocusOutEvent>(focusEvent =>
            {
                assign(field.value);
                AssetDatabase.SaveAssets();
            });
            return field;
        }

        private void ChangePreset(SdkConfiguration active, Action change)
        {
            Context.Project.Modify(active, "Change player settings", change);
            Context.Project.ApplyPreset(active);
            Render();
        }

        private void ChangeSettings(Action change)
        {
            change();
            Settings.Persist();
            Render();
        }

        private void Browse()
        {
            string selected = EditorUtility.OpenFolderPanel(Context.Text("build.buildFolder"), Settings.BuildPath, "");

            if (string.IsNullOrEmpty(selected))
            {
                return;
            }

            string project = Path.GetFullPath(".").Replace('\\', '/') + "/";
            string normalized = selected.Replace('\\', '/');
            string value = normalized.StartsWith(project) ? normalized.Substring(project.Length) : normalized;
            ChangeSettings(() => Settings.BuildPath = value);
        }

        private void OpenBuildFolder()
        {
            string folder = Path.GetFullPath(Settings.BuildPath);
            Directory.CreateDirectory(folder);
            EditorUtility.RevealInFinder(folder);
        }

        private void OpenAdvanced(SdkConfiguration active)
        {
            if (_tab == BuildSettingsTab)
            {
                _advanced = _advanced == false;
                Render();
                return;
            }

            Context.SelectedConfiguration = active;
            NavigateTo(ToolkitSectionId.ConfigurationDetails);
        }

        private void RunBuild(SdkConfiguration active)
        {
            _lastResult = _builds.Build(Settings, active);

            if (_lastResult.IsSuccess)
            {
                Context.Report(StatusKind.Success, "build.done", Settings.BuildNumber, (_lastResult.TotalBytes / SdkBuildService.BytesPerMegabyte).ToString("0.0", CultureInfo.InvariantCulture), _lastResult.OutputPath);
            }
            else
            {
                Context.Report(StatusKind.Error, "build.failed");
            }

            Render();
        }
    }
}
