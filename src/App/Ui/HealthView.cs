// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Controls.Documents;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Checks of the last scan (see <see cref="Health"/>, <see cref="ProjectChecks"/>): warnings first, then guidelines; a row opens the skill, plugin or project.</summary>
internal class HealthView(Ctx x)
{
    private bool _all;   // also show guidelines (information), not only warnings

    public Control Build()
    {
        var issues = x.S.AllHealth.ToList();
        int warn = issues.Count(i => i.Finding.Warning), info = issues.Count - warn;
        var head = Head();
        var pills = Pills([($"Warnings {warn:N0}", "w"), ($"All {issues.Count:N0}", "a")], _all ? "a" : "w", v =>
        {
            _all = v == "a";
            x.Refresh();
        });
        DockPanel.SetDock(pills, Dock.Right);
        head.Children.Add(pills);
        head.Children.Add(H1("Health"));
        // One line, and what each area checks behind the ⓘ (four lines of text above the findings drew the eye first)
        var help = IconBtn("info", "What Health checks", () => { });
        help.Flyout = InfoFlyout.Make(HeaderHelp.Panel("What Health checks",
        [
            ("Safety", "Findings to review in installed plugins and skills: hidden text, download-and-run commands, missing hook scripts."),
            ("Config files", "Your user-level settings and MCP files."),
            ("Models", "Config files that pin a model which retires within a year (a warning within 90 days), from the model data."),
            ("Skills", "Checked against the Agent Skills format (agentskills.io), Claude Code's skill-list budget and duplicate names."),
            ("Plugins", "Plugins that are missing or run programs."),
            ("Projects", "Instruction files over an app's limit, rules that never load, text loaded twice, broken links, secrets and permission settings in config files. Details on each project page."),
        ]), Avalonia.Controls.PlacementMode.BottomEdgeAlignedLeft);
        var intro = Row(Txt("Checks of your plugins, skills, config files, models and projects. Nothing is run, and no finding does not mean safe.", TextSize.Small, false, Muted)
            .With(t => t.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center), help);

        var page = new List<Control> { head, intro };
        if (!x.S.HealthReady)
        {
            page.Add(Busy.Status("Checking projects…", out _));   // the projects' checks follow the scan; the page redraws when they are done
        }

        var shown = issues.Where(i => _all || i.Finding.Warning).ToList();
        if (shown.Count == 0)
        {
            page.Add(Card(Row(Icon("info", IconSize.M).Themed(TextElement.ForegroundProperty, SuccessMark), Txt(issues.Count == 0 ? "Nothing to report." : $"No warnings. {info:N0} guidelines: choose All to see them.", TextSize.Body))));
        }

        foreach (var g in shown.GroupBy(i => i.Area))
        {
            var rows = g.OrderByDescending(i => i.Finding.Warning).ThenBy(i => i.Subject, StringComparer.OrdinalIgnoreCase).Select(i => new TableRow(
            [
                Icon(i.Finding.Warning ? "warning" : "info", IconSize.S).Themed(TextElement.ForegroundProperty, i.Finding.Warning ? WarningMark : Muted),
                Txt(i.Subject, TextSize.Body, true), i.App == "" ? new Panel() : DetailPanel.AppLink(x, i.App, i.App), Txt(i.Finding.Text, TextSize.Small)
            ], i.Item is { } it ? () => x.Open(it) : i.Project is { } p ? () => x.Go("Project:" + p) : null));
            page.Add(Section(g.Key switch { "Skills" => "sparkle", "Projects" => "folder", "Safety" => "eye_off", "Config files" => "settings", "Models" => "brain_circuit", _ => "puzzle_piece" }, $"{g.Key} · {g.Count():N0}",
                Table.Build([new Col("", "24"), Cols.Name("Name", "1.4*"), Cols.App(), new Col("Finding", "4*")], rows)));
        }
        return Page([.. page]);
    }
}
