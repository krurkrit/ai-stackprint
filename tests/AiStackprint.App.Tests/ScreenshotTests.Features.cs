// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Nodes;
using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace AiStackprint.App.Tests;

public sealed partial class ScreenshotTests
{
    [AvaloniaFact]
    public void Features_and_dialogs()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        var data = JsonNode.Parse("""
            {
              "claude-opus-5-5": { "provider": "anthropic", "contextWindow": 1000000, "maxOutput": 128000, "retires": "2027-02-01", "price": { "input": 4, "output": 20 } },
              "gpt-6": { "provider": "openai", "contextWindow": 400000, "price": { "input": 2, "output": 8 } }
            }
            """)!.AsObject();
        var file = Path.Combine(_tmp, "models.json");
        var edits = new ModelEdits(() => ModelCatalog.Rows(data, file), (k, v) => ModelCatalog.Save(data, file, k, v), (k, f) => ModelCatalog.Reset(file, k, f));
        foreach (var theme in _themes)
        {
            var t = theme.ToLowerInvariant();
            Style(theme);
            var s = State();

            // Apps grouped by category: the Expand all / Collapse all icons over the table
            var apps = Open(new AppsView(Context(s)).Build());
            if (apps.GetVisualDescendants().OfType<CheckBox>().FirstOrDefault(c => c.Content as string == "Category") is { } byCategory)
            {
                byCategory.IsChecked = true;
                Settle();
            }

            Shot(apps, $"feature-apps-grouped-{t}");
            apps.Close();

            // Models: the compare tab, then the editor with its date picker and the clear button
            var models = new Window
            {
                Width = 1280,
                Height = 900
            };
            var mx = Context(new AppState { State = new UiState() }, models);
            var view = new ModelsView(mx, edits, _ => { });
            models.Content = new Border { Child = view.Build(null) }.Themed(Border.BackgroundProperty, W.MainKey);
            models.Show();
            Shot(models, $"feature-models-{t}");
            models.Close();

            var editor = Dialogs.ModelEditor(edits.Rows().Single(r => r.Key == "claude-opus-5-5"), null, edits);
            editor.Show();
            Settle();
            Shot(editor, $"feature-model-editor-{t}");
            editor.Close();

            var add = Dialogs.ModelEditor(null, "my-local", edits);
            add.Show();
            Settle();
            Shot(add, $"feature-model-add-{t}");
            add.Close();

            // Export and import
            var export = Dialogs.ExportChoice(_ => { });
            export.Show();
            Settle();
            Shot(export, $"feature-export-{t}");
            export.Close();

            var plan = new ImportPlan([], false,
                [new(DataParts.Settings, "theme", Phrase.Raw("System"), Phrase.Raw("Dark")), new(DataParts.Models, "claude-opus-5-5 · price.input", Phrase.Raw("4"), Phrase.Raw("5"))],
                ["/gone/demo"], [Phrase.Raw("Settings: Check for updates is not imported (network calls stay as they are here).")]);
            var import = Dialogs.ImportPreview(plan, _ => { });
            import.Show();
            Settle();
            Shot(import, $"feature-import-{t}");
            import.Close();

            // The Dashboard's Updates card, while the update check is on
            s.Settings.CheckItemUpdates = true;
            s.Updates = SampleUpdates();
            var dashboard = Open(DashboardView.Build(Context(s)), 1280, 1200);
            Shot(dashboard, $"feature-dashboard-updates-{t}");
            dashboard.Close();
        }
    }

    /// <summary>Two apps, four plugins and a cloned skill with a newer version, and two plugins that cannot be checked.</summary>
    private static UpdateReport SampleUpdates()
    {
        static UpdateItem Plugin(string name, string? latest) =>
            new("Plugin", name, name, "claude-code", "1.2.0", latest, latest == null ? UpdateStatus.Unknown : UpdateStatus.Available, latest == null ? Phrase.Raw("no marketplace of this name is set up") : null);
        return new(DateTime.UtcNow, new()
        {
            ["npm"] = new(DateTime.UtcNow, true, Phrase.Raw("2 updates"),
            [
                new("App", "@anthropic-ai/claude-code", "Claude Code", "claude-code", "2.0.14", "2.0.21", UpdateStatus.Available),
                new("App", "@google/gemini-cli", "Gemini CLI", "gemini-cli", "0.8.2", "0.9.0", UpdateStatus.Available),
            ]),
            ["marketplace"] = new(DateTime.UtcNow, true, Phrase.Raw("4 updates"),
                [Plugin("git-helper@mk", "1.3.0"), Plugin("pdf-tools@mk", "2.2.0"), Plugin("review@mk", "0.4.0"), Plugin("lint@mk", "1.2.1"), Plugin("mine@local", null), Plugin("notes@local", null)]),
            ["git"] = new(DateTime.UtcNow, true, Phrase.Raw("1 update"), [new("Skill", "/s/deploy", "deploy", "claude-code", "a1b2c3d4e5f6", "e4f5a6b7c8d9", UpdateStatus.Available) { Changes = 0 }]),
        });
    }
}
