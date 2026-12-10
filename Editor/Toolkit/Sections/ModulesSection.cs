using System.Collections.Generic;
using Elora.SDK.Editor.Toolkit.Components;
using Elora.SDK.Editor.Toolkit.Data;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Toolkit.Sections
{
    public class ModulesSection : ToolkitSection
    {
        private const string SelectionKey = "Elora.SDK.Toolkit.Module";
        private const string AnalyticsKey = "module.analytics";

        private readonly Dictionary<string, ToolkitSection> _pages;
        private readonly ToolkitSection _analytics;

        public ModulesSection(ToolkitContext context) : base(context)
        {
            _pages = new Dictionary<string, ToolkitSection>
            {
                { "_data", new SavesSection(context) },
                { "_payments", new PurchasesSection(context) },
                { "_languageProvider", new LanguagesSection(context) },
                { "_leaderboards", new LeaderboardsSection(context) },
                { "_flags", new FlagsSection(context) }
            };
            _analytics = new AnalyticsSection(context);
        }

        public override ToolkitSectionId Id => ToolkitSectionId.Modules;

        public override ToolkitStatus Status => new ToolkitStatus(StatusKind.Information, "", "");

        protected override string TemplateName => "ModulesSection";

        protected override void OnRendered()
        {
            VisualElement body = Require<VisualElement>("modules-body");
            SdkConfiguration active = Context.Project.Active;

            if (active == null)
            {
                EmptyState empty = new EmptyState { TitleKey = "configurations.emptyTitle", IconName = "configurations" };
                empty.Add(Button("build.createConfiguration", ToolkitButton.SecondaryVariant, "plus", () => NavigateTo(ToolkitSectionId.Configurations)));
                body.Add(empty);
                return;
            }

            Require<SectionHeader>("modules-header").Description = Context.Text("modules.descriptionFormat", active.DisplayName);
            MasterDetail modules = new MasterDetail(SelectionKey, Render);

            foreach (ModuleSlot slot in Context.Modules.All)
            {
                ModuleSlot captured = slot;
                modules.Add(slot.NameKey, () => Page(captured));
            }

            if (Context.AnalyticsInstalled)
            {
                modules.Add(AnalyticsKey, () => Rendered(_analytics));
            }

            modules.Build();
            body.Add(modules);
        }

        private VisualElement Page(ModuleSlot slot)
        {
            if (_pages.TryGetValue(slot.PropertyName, out ToolkitSection page))
            {
                return Rendered(page);
            }

            VisualElement column = Column(16);
            column.Add(new SectionHeader { TitleKey = slot.NameKey });
            column.Add(ProviderField(slot.PropertyName));
            return column;
        }

        private VisualElement Rendered(ToolkitSection page)
        {
            page.Render();
            return page.Root;
        }
    }
}
