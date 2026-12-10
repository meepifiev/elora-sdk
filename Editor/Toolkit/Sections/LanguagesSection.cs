using System;
using System.Collections.Generic;
using Elora.SDK.Editor.Toolkit.Components;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Elora.SDK.Editor.Toolkit.Sections
{
    public class LanguagesSection : ToolkitSection
    {
        private const int ColumnCount = 3;
        private const float ControlWidth = 240f;
        private const float TargetWidth = 140f;

        public LanguagesSection(ToolkitContext context) : base(context)
        {
        }

        public override ToolkitSectionId Id => ToolkitSectionId.Modules;

        public override ToolkitStatus Status => new ToolkitStatus(StatusKind.Information, "", "");

        protected override string TemplateName => "LanguagesSection";

        private EloraSDKSettings Settings => Context.Project.Settings;

        protected override void OnRendered()
        {
            VisualElement body = Require<VisualElement>("languages-body");
            body.Add(ProviderField("_languageProvider"));
            body.Add(CreateProjectCard());
            body.Add(CreateReplacementsCard());
        }

        private VisualElement CreateProjectCard()
        {
            Language[] all = (Language[])Enum.GetValues(typeof(Language));
            Card card = new Card { TitleKey = "languages.projectLanguages", Spacing = 12 };
            card.Header.Add(TextLabel(Context.Text("languages.selectedCountFormat", Settings.SupportedLanguages.Count, all.Length), "elora-card__caption"));

            VisualElement grid = new VisualElement();
            grid.AddToClassList("elora-language-grid");
            int perColumn = (all.Length + ColumnCount - 1) / ColumnCount;

            for (int column = 0; column < ColumnCount; column++)
            {
                VisualElement columnElement = new VisualElement();
                columnElement.AddToClassList("elora-language-column");
                columnElement.EnableInClassList("elora-language-column--last", column == ColumnCount - 1);

                for (int index = column * perColumn; index < Math.Min(all.Length, (column + 1) * perColumn); index++)
                {
                    Language language = all[index];
                    Checkbox checkbox = new Checkbox(Context.Text("language." + language), Settings.SupportedLanguages.Contains(language));
                    checkbox.ValueChanged += value => ToggleProjectLanguage(language, value);
                    columnElement.Add(checkbox);
                }

                grid.Add(columnElement);
            }

            card.Add(grid);

            FieldRow defaultRow = new FieldRow("languages.default", FieldRow.DefaultLabelWidth) { NoteKey = "languages.defaultHint" };
            Dropdown defaultLanguage = new Dropdown();
            Fit(defaultLanguage, ControlWidth);
            List<Language> supported = new List<Language>(Settings.SupportedLanguages);
            defaultLanguage.choices = LanguageNames(supported);
            defaultLanguage.index = supported.IndexOf(Settings.DefaultLanguage);
            defaultLanguage.RegisterValueChangedCallback(_ => ChangeDefault(supported, defaultLanguage.index));
            defaultRow.Add(defaultLanguage);
            card.Add(defaultRow);
            return card;
        }

        private VisualElement CreateReplacementsCard()
        {
            Card card = new Card { TitleKey = "languages.replacements" };
            VisualElement table = new VisualElement();
            table.AddToClassList("elora-table");
            List<LanguageReplacement> replacements = Settings.LanguageReplacements;

            for (int index = 0; index < replacements.Count; index++)
            {
                int captured = index;
                LanguageReplacement replacement = replacements[index];
                VisualElement row = new VisualElement();
                row.AddToClassList("elora-table__row");
                row.EnableInClassList("elora-table__row--head", index == 0);
                VisualElement from = Row(6);
                from.AddToClassList("elora-grow");
                from.Add(new Icon("languages", 14, "muted"));
                from.Add(TextLabel(Context.Text("language." + replacement.From), "elora-text"));
                row.Add(from);
                row.Add(TextLabel("→", "elora-text", "elora-text--muted"));
                Dropdown to = new Dropdown();
                Fit(to, TargetWidth);
                to.style.marginLeft = 8;
                List<Language> targets = new List<Language>(Settings.SupportedLanguages);
                to.choices = LanguageNames(targets);
                to.index = targets.IndexOf(replacement.To);
                to.RegisterValueChangedCallback(_ => ChangeReplacementTarget(captured, targets, to.index));
                row.Add(to);
                IconButton remove = new IconButton("close", 24);
                remove.style.marginLeft = 6;
                remove.clicked += () => RemoveReplacement(captured);
                row.Add(remove);
                table.Add(row);
            }

            if (replacements.Count > 0)
            {
                card.Add(table);
            }

            VisualElement actions = new VisualElement();
            actions.AddToClassList("elora-row");
            ToolkitButton add = Button("languages.addReplacement", ToolkitButton.SecondaryVariant, "plus", ShowReplacementMenu);
            add.Compact = true;
            actions.Add(add);
            card.Add(actions);
            return card;
        }

        private List<string> LanguageNames(List<Language> languages)
        {
            List<string> names = new List<string>();

            foreach (Language language in languages)
            {
                names.Add(Context.Text("language." + language));
            }

            return names;
        }

        private void ToggleProjectLanguage(Language language, bool enabled)
        {
            EloraSDKSettings settings = Settings;

            if (enabled == false && settings.SupportedLanguages.Count == 1 && settings.SupportedLanguages.Contains(language))
            {
                Context.Report(StatusKind.Warning, "languages.lastLanguage");
                Render();
                return;
            }

            Context.Project.Modify(settings, "Change project languages", () =>
            {
                if (enabled && settings.SupportedLanguages.Contains(language) == false)
                {
                    settings.SupportedLanguages.Add(language);
                }
                else if (enabled == false)
                {
                    settings.SupportedLanguages.Remove(language);

                    if (settings.DefaultLanguage == language)
                    {
                        settings.DefaultLanguage = settings.SupportedLanguages[0];
                    }
                }
            });

            Render();
        }

        private void ChangeDefault(List<Language> supported, int index)
        {
            if (index < 0 || index >= supported.Count)
            {
                return;
            }

            EloraSDKSettings settings = Settings;
            Context.Project.Modify(settings, "Change default language", () => settings.DefaultLanguage = supported[index]);
        }

        private void ShowReplacementMenu()
        {
            GenericMenu menu = new GenericMenu();
            EloraSDKSettings settings = Settings;

            foreach (Language language in (Language[])Enum.GetValues(typeof(Language)))
            {
                bool used = settings.SupportedLanguages.Contains(language) || settings.LanguageReplacements.Exists(replacement => replacement.From == language);

                if (used)
                {
                    continue;
                }

                Language captured = language;
                menu.AddItem(new GUIContent(Context.Text("language." + language)), false, () => AddReplacement(captured));
            }

            menu.ShowAsContext();
        }

        private void AddReplacement(Language from)
        {
            EloraSDKSettings settings = Settings;
            Context.Project.Modify(settings, "Add language replacement", () => settings.LanguageReplacements.Add(new LanguageReplacement(from, settings.DefaultLanguage)));
            Render();
        }

        private void ChangeReplacementTarget(int index, List<Language> targets, int targetIndex)
        {
            if (targetIndex < 0 || targetIndex >= targets.Count)
            {
                return;
            }

            EloraSDKSettings settings = Settings;
            Language from = settings.LanguageReplacements[index].From;
            Context.Project.Modify(settings, "Change language replacement", () => settings.LanguageReplacements[index] = new LanguageReplacement(from, targets[targetIndex]));
        }

        private void RemoveReplacement(int index)
        {
            EloraSDKSettings settings = Settings;
            Context.Project.Modify(settings, "Remove language replacement", () => settings.LanguageReplacements.RemoveAt(index));
            Render();
        }
    }
}
