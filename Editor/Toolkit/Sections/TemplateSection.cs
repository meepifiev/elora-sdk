using System;
using System.Collections.Generic;
using System.Globalization;
using Elora.SDK.Editor.Configuration;
using Elora.SDK.Editor.Toolkit.Components;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Toolkit.Sections
{
    public class TemplateSection : ToolkitSection
    {
        private const int LabelWidth = FieldRow.DefaultLabelWidth;
        private const int ControlWidth = 240;
        private const int SwatchWidth = 160;
        private const int NumberWidth = 96;
        private const int PreviewWidth = 400;
        private const int PreviewPadding = 34;
        private const int MobilePreviewWidth = 240;
        private const int DesktopPreviewHeight = 250;
        private const int MobilePreviewHeight = 460;
        private const int ColumnGap = 12;
        private const int MinimumSettingsWidth = 440;
        private const float StartProgress = 0.55f;

        private readonly LogoMode[] _logoModes = { LogoMode.Default, LogoMode.JtlStudio, LogoMode.Custom, LogoMode.None };
        private readonly TemplateService _template = new TemplateService();
        private readonly TemplatePreview _preview = new TemplatePreview { Progress = StartProgress };
        private bool _mobilePreview;

        public TemplateSection(ToolkitContext context) : base(context)
        {
        }

        public override ToolkitSectionId Id => ToolkitSectionId.Template;

        public override ToolkitStatus Status => new ToolkitStatus(StatusKind.Information, "", "");

        protected override string TemplateName => "TemplateSection";

        private EloraSDKEditorSettings Settings => EloraSDKEditorSettings.instance;

        private int FrameWidth => _mobilePreview ? MobilePreviewWidth : PreviewWidth;

        private int FrameHeight => _mobilePreview ? MobilePreviewHeight : DesktopPreviewHeight;

        protected override void OnRendered()
        {
            SectionHeader header = Require<SectionHeader>("template-header");
            VisualElement body = Require<VisualElement>("template-body");

            SdkConfiguration active = Context.Project.Active;

            if (active != null && new PlatformCatalog().TargetOf(active.Platform) != BuildTarget.WebGL)
            {
                EmptyState webOnly = new EmptyState { TitleKey = "template.webOnly", IconName = "template" };
                webOnly.style.flexGrow = 1;
                body.Add(webOnly);
                return;
            }

            if (_template.IsInstalled == false)
            {
                EmptyState empty = new EmptyState { TitleKey = "template.notInstalled", IconName = "template" };
                empty.style.flexGrow = 1;
                empty.Add(Button("template.install", ToolkitButton.PrimaryVariant, "plus", Install));
                body.Add(empty);
                return;
            }

            header.Add(new Badge("template.installed", Badge.SuccessVariant));
            header.Add(Button("template.reinstall", ToolkitButton.GhostVariant, "refresh", Install));
            header.Add(Button("template.remove", ToolkitButton.GhostVariant, "delete", Uninstall));

            VisualElement settings = Column(12);
            settings.AddToClassList("elora-basis");
            settings.style.minWidth = 0;
            settings.Add(CreateLogoCard());
            settings.Add(CreateBackgroundCard("template.loadingScreen", Settings.LoaderBackground));
            settings.Add(CreateProgressCard());
            if (_template.PageFollowsLoader(Settings) == false)
            {
                settings.Add(CreateBackgroundCard("template.pageBackground", Settings.PageBackground));
            }

            settings.Add(CreateCanvasCard());
            body.Add(settings);
            VisualElement preview = CreatePreviewCard();
            body.Add(preview);
            body.RegisterCallback<GeometryChangedEvent>(geometryEvent => ArrangeColumns(body, settings, preview));
            RefreshPreview();
        }

        private void ArrangeColumns(VisualElement body, VisualElement settings, VisualElement preview)
        {
            bool stacked = body.resolvedStyle.width < MinimumSettingsWidth + ColumnGap + PreviewWidth + PreviewPadding;
            FlexDirection direction = stacked ? FlexDirection.Column : FlexDirection.Row;

            if (body.resolvedStyle.flexDirection == direction)
            {
                return;
            }

            body.style.flexDirection = direction;
            settings.style.flexBasis = stacked ? new StyleLength(StyleKeyword.Auto) : new StyleLength(0f);
            settings.style.flexGrow = stacked ? 0 : 1;
            settings.style.alignSelf = stacked ? Align.Stretch : Align.Auto;
            preview.style.marginLeft = stacked ? 0 : ColumnGap;
            preview.style.marginTop = stacked ? ColumnGap : 0;
        }

        private VisualElement CreateLogoCard()
        {
            Card card = new Card { TitleKey = "template.logo" };
            card.Add(Field("template.logoSource", Segments("template.logoModes", Array.IndexOf(_logoModes, Settings.LogoMode), index => Rebuild(() => Settings.LogoMode = _logoModes[index]))));

            if (Settings.LogoMode == LogoMode.Custom)
            {
                card.Add(Field("template.logoFile", TextureInput(Settings.Logo, texture => Settings.Logo = texture)));
            }

            if (Settings.LogoMode != LogoMode.None)
            {
                card.Add(Field("template.logoSize", IntegerInput(() => Settings.LogoSize, value => Settings.LogoSize = value, "unit.px")));
            }

            return card;
        }

        private VisualElement CreateBackgroundCard(string titleKey, TemplateBackground background)
        {
            Card card = new Card { TitleKey = titleKey };
            card.Add(Field("template.background", Segments("template.backgroundKinds", (int)background.Kind, index => Rebuild(() => background.Kind = (BackgroundKind)index))));

            switch (background.Kind)
            {
                case BackgroundKind.Gradient:
                    card.Add(Field("template.gradientFrom", ColorInput(background.GradientFrom, color => background.GradientFrom = color)));
                    card.Add(Field("template.gradientTo", ColorInput(background.GradientTo, color => background.GradientTo = color)));
                    card.Add(Field("template.gradientShape", Segments("template.gradientShapes", background.Radial ? 1 : 0, index => Rebuild(() => background.Radial = index == 1))));

                    if (background.Radial == false)
                    {
                        card.Add(Field("template.angle", IntegerInput(() => background.Angle, value => background.Angle = value, "unit.deg")));
                    }

                    break;

                case BackgroundKind.Image:
                    card.Add(Field("template.image", TextureInput(background.Image, texture => background.Image = texture)));
                    card.Add(Field("template.backgroundColor", ColorInput(background.Color, color => background.Color = color)));
                    break;

                default:
                    card.Add(Field("template.backgroundColor", ColorInput(background.Color, color => background.Color = color)));
                    break;
            }

            return card;
        }

        private VisualElement CreateProgressCard()
        {
            ProgressStyle style = Settings.ProgressStyle;
            bool ring = style == ProgressStyle.Ring;
            Card card = new Card { TitleKey = "template.progressBar" };
            card.Add(Field("template.progressStyle", Segments("template.progressStyles", (int)style, index => Rebuild(() => Settings.ProgressStyle = (ProgressStyle)index))));
            card.Add(Field("template.fillStyle", Segments("template.fillStyles", Settings.ProgressGradient ? 1 : 0, index => Rebuild(() => Settings.ProgressGradient = index == 1))));
            card.Add(Field(Settings.ProgressGradient ? "template.gradientFrom" : "template.fill", ColorInput(Settings.ProgressFill, color => Settings.ProgressFill = color, true)));

            if (Settings.ProgressGradient)
            {
                card.Add(Field("template.gradientTo", ColorInput(Settings.ProgressFillTo, color => Settings.ProgressFillTo = color, true)));
            }

            card.Add(Field("template.track", ColorInput(Settings.ProgressTrack, color => Settings.ProgressTrack = color, true)));

            if (ring)
            {
                card.Add(Field("template.ringSize", IntegerInput(() => Settings.ProgressRingSize, value => Settings.ProgressRingSize = value, "unit.px")));
                card.Add(Field("template.ringThickness", IntegerInput(() => Settings.ProgressHeight, value => Settings.ProgressHeight = value, "unit.px")));
            }
            else
            {
                card.Add(Field("template.progressWidth", IntegerInput(() => Settings.ProgressWidthPercent, value => Settings.ProgressWidthPercent = value, "unit.percent")));
                card.Add(Field("template.progressHeight", IntegerInput(() => Settings.ProgressHeight, value => Settings.ProgressHeight = value, "unit.px")));
                card.Add(Field("template.progressRadius", IntegerInput(() => Settings.ProgressRadius, value => Settings.ProgressRadius = value, "unit.px")));
                card.Add(Field("template.borderWidth", IntegerInput(() => Settings.ProgressBorderWidth, value => Settings.ProgressBorderWidth = value, "unit.px")));
                card.Add(Field("template.borderColor", ColorInput(Settings.ProgressBorderColor, color => Settings.ProgressBorderColor = color, true)));
                card.Add(Field("template.padding", IntegerInput(() => Settings.ProgressPadding, value => Settings.ProgressPadding = value, "unit.px")));
            }

            card.Add(Field("template.progressPosition", Segments("template.positions", Settings.ProgressAtBottom ? 1 : 0, index => Update(() => Settings.ProgressAtBottom = index == 1))));
            card.Add(Field("template.loadingText", TextInput(Settings.LoadingText, value => Settings.LoadingText = value)));
            card.Add(Field("template.textColor", ColorInput(Settings.TextColor, color => Settings.TextColor = color)));
            return card;
        }

        private VisualElement CreateCanvasCard()
        {
            Card card = new Card { TitleKey = "template.canvas" };
            card.Add(Field("template.fixedAspect", Switch(Settings.FixedAspect, value => Rebuild(() => Settings.FixedAspect = value))));

            if (Settings.FixedAspect)
            {
                TextField ratio = TextInput(Settings.AspectRatio, value => Settings.AspectRatio = value);
                ratio.style.maxWidth = NumberWidth;
                card.Add(Field("template.aspectRatio", ratio));
                card.Add(Localized("template.aspectHint", "elora-text--caption"));
                card.Add(Field("template.freeOnMobile", Switch(Settings.FreeAspectOnMobile, value => Update(() => Settings.FreeAspectOnMobile = value))));
                card.Add(Field("template.pageAsLoader", Switch(Settings.PageUsesLoaderBackground, value => Rebuild(() => Settings.PageUsesLoaderBackground = value))));
            }

            card.Add(Field("template.pixelRatioDesktop", PixelRatioInput(Settings.DesktopPixelRatioMode, () => Settings.DesktopPixelRatio, mode => Settings.DesktopPixelRatioMode = mode, value => Settings.DesktopPixelRatio = value)));
            card.Add(Field("template.pixelRatioMobile", PixelRatioInput(Settings.MobilePixelRatioMode, () => Settings.MobilePixelRatio, mode => Settings.MobilePixelRatioMode = mode, value => Settings.MobilePixelRatio = value)));
            return card;
        }

        private VisualElement PixelRatioInput(PixelRatioMode mode, Func<float> read, Action<PixelRatioMode> assignMode, Action<float> assignValue)
        {
            VisualElement row = Row(8);
            row.style.flexGrow = 1;
            row.style.minWidth = 0;
            Dropdown modes = new Dropdown();
            modes.style.width = 180;
            modes.style.flexShrink = 1;
            modes.style.minWidth = 0;
            modes.choices = new List<string>(Context.Localization.GetList("template.pixelRatioModes"));
            modes.index = (int)mode;
            modes.RegisterValueChangedCallback(changeEvent => Rebuild(() => assignMode((PixelRatioMode)modes.index)));
            row.Add(modes);

            if (mode != PixelRatioMode.Auto)
            {
                NumberFieldWithUnit number = new NumberFieldWithUnit { Width = 72 };
                number.Value = read().ToString("0.##", CultureInfo.InvariantCulture);
                number.Input.RegisterCallback<FocusOutEvent>(focusEvent =>
                {
                    bool valid = float.TryParse(number.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed);
                    number.Error = valid == false;

                    if (valid)
                    {
                        Update(() => assignValue(parsed));
                        number.Value = read().ToString("0.##", CultureInfo.InvariantCulture);
                    }
                });
                row.Add(number);
            }

            return row;
        }

        private VisualElement CreatePreviewCard()
        {
            Card card = new Card { TitleKey = "template.preview" };
            card.style.width = PreviewWidth + PreviewPadding;
            card.style.flexShrink = 0;
            card.style.alignSelf = Align.FlexStart;
            card.style.marginLeft = ColumnGap;

            SegmentedControl device = new SegmentedControl();
            device.SetChoices(Context.Localization.GetList("template.previewDevices"));
            device.Index = _mobilePreview ? 1 : 0;
            device.IndexChanged += index =>
            {
                _mobilePreview = index == 1;
                Render();
            };
            card.Header.Add(device);

            card.Add(_preview);

            RangeSlider progress = new RangeSlider { Value = _preview.Progress };
            progress.ValueChanged += value => _preview.Progress = value;
            FieldRow progressRow = new FieldRow("template.progress", 96);
            progressRow.Add(progress);
            card.Add(progressRow);
            return card;
        }

        private void RefreshPreview()
        {
            _preview.Show(Settings, _template.LogoTexture(Settings), FrameWidth, FrameHeight);
        }

        private FieldRow Field(string labelKey, VisualElement control)
        {
            FieldRow row = new FieldRow(labelKey, LabelWidth);
            row.Add(control);
            return row;
        }

        private SegmentedControl Segments(string choicesKey, int index, Action<int> onChanged)
        {
            SegmentedControl control = new SegmentedControl();
            control.SetChoices(Context.Localization.GetList(choicesKey));
            control.Index = index;
            control.IndexChanged += onChanged;
            return control;
        }

        private SwitchToggle Switch(bool value, Action<bool> onChanged)
        {
            SwitchToggle toggle = new SwitchToggle(value);
            toggle.ValueChanged += onChanged;
            return toggle;
        }

        private ObjectField TextureInput(Texture2D value, Action<Texture2D> assign)
        {
            ObjectField field = new ObjectField { objectType = typeof(Texture2D), allowSceneObjects = false, value = value };
            field.AddToClassList("elora-object-field");
            field.style.maxWidth = ControlWidth;
            field.style.flexGrow = 1;
            field.style.flexShrink = 1;
            field.style.minWidth = 0;
            field.RegisterValueChangedCallback(changeEvent => Update(() => assign(changeEvent.newValue as Texture2D)));
            return field;
        }

        private ColorSwatchField ColorInput(Color value, Action<Color> assign, bool alpha = false)
        {
            ColorSwatchField field = new ColorSwatchField { ShowAlpha = alpha, Value = value };
            Fit(field, SwatchWidth);
            field.ValueChanged += color => Update(() => assign(color));
            return field;
        }

        private NumberFieldWithUnit IntegerInput(Func<int> read, Action<int> assign, string unitKey)
        {
            NumberFieldWithUnit field = new NumberFieldWithUnit { UnitKey = unitKey, Width = NumberWidth };
            field.Value = read().ToString(CultureInfo.InvariantCulture);
            field.Input.RegisterCallback<FocusOutEvent>(focusEvent =>
            {
                bool valid = int.TryParse(field.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed);
                field.Error = valid == false;

                if (valid)
                {
                    Update(() => assign(parsed));
                    field.Value = read().ToString(CultureInfo.InvariantCulture);
                }
            });
            return field;
        }

        private TextField TextInput(string value, Action<string> assign)
        {
            TextField field = new TextField { value = value };
            field.AddToClassList("elora-field");
            field.AddToClassList("elora-grow");
            field.style.minWidth = 0;
            field.style.maxWidth = ControlWidth;
            field.RegisterCallback<FocusOutEvent>(focusEvent => Update(() => assign(field.value)));
            return field;
        }

        private void Install()
        {
            _template.Install();
            Context.Report(StatusKind.Success, "template.installedTo", TemplateService.TemplateFolder);
            Render();
        }

        private void Uninstall()
        {
            if (Context.Confirm("template.removeTitle", "template.removeMessage", "template.remove") == false)
            {
                return;
            }

            _template.Uninstall();
            Context.Report(StatusKind.Information, "template.removed");
            Render();
        }

        private void Update(Action change)
        {
            change();
            Settings.Persist();
            RefreshPreview();
        }

        private void Rebuild(Action change)
        {
            change();
            Settings.Persist();
            Render();
        }
    }
}
