// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Controls.Documents;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Checks of the last scan (see <see cref="Health"/>, <see cref="ProjectChecks"/>), one card per area, warnings first. The tool bar (<see cref="FilterBar{T}"/>)
/// has the search and Severity, Area and App menus, like the other pages; a row opens the skill, plugin or project, and a row with a fix has its button (<c>HealthView.Fix</c>).
/// </summary>
internal partial class HealthView(Ctx x)
{
    private const string Warning = "Warning", Guideline = "Guideline", NoApp = "";
    private string _query = "";
    private readonly HashSet<string> _offSeverity = [], _offAreas = [], _offApps = [];
    private FilterBar<HealthIssue>? _bar;
    private ContentControl _list = new();
    private TextBox? _box;

    /// <summary>The page was left: new controls for the next visit, so nothing here keeps the old page in memory (see <see cref="ItemBrowser.Leave"/>).</summary>
    public void Leave()
    {
        _list = new();
        _box = null;
        _bar?.Leave();
    }

    private FilterBar<HealthIssue> Bar()
    {
        if (_bar != null)
        {
            return _bar;
        }

        _bar = new FilterBar<HealthIssue>(() => _query, Fill, () =>
        {
            _query = "";
            _box?.Text = "";
        });
        _bar.Add("filter.severity", _offSeverity, i => [i.Finding.Warning ? Warning : Guideline], order: vs => vs.OrderByDescending(v => v == Warning));
        _bar.Add("filter.area", _offAreas, i => [i.Area]);
        _bar.Add("filter.app", _offApps, i => [i.App], v => v == NoApp ? "No app" : x.AppName(v), vs => vs.OrderBy(v => v == NoApp).ThenBy(x.AppName, StringComparer.OrdinalIgnoreCase));
        return _bar;
    }

    public Control Build()
    {
        var head = Head();
        // What each area checks is behind the ⓘ next to the title (text above the findings drew the eye first)
        head.Children.Add(PageIntro.Titled("Health", "What Health checks",
            ("What", "Read-only checks. A clean result does not guarantee safety."),
            ("Safety", "Findings to review in installed plugins and skills: hidden text, download-and-run commands, missing hook scripts."),
            ("Config files", "Your user-level settings and MCP files, and how long Claude Code keeps its session files (cleanupPeriodDays)."),
            ("Models", "Config files that pin a model which retires within a year (a warning within 90 days), from the model data."),
            ("Skills", "Checked against the Agent Skills format (agentskills.io), Claude Code's skill-list budget and duplicate names."),
            ("Plugins", "Plugins that are missing or run programs."),
            ("Projects", "Instruction files over an app's limit, rules that never load, text loaded twice, broken links, secrets and permission settings in config files. Details on each project page.")));

        var page = new List<Control> { head };
        if (!x.S.HealthReady)
        {
            page.Add(Busy.Status("Checking projects…", out _));   // the projects' checks follow the scan; the page redraws when they are done
        }

        _box ??= SearchBox("Search name, app or finding").With(b => b.Text = _query).OnPause(t =>
        {
            _query = t.Trim();
            Fill();
        });
        page.Add(Bar().Build(_box));
        Fill();
        page.Add(_list.Free());
        return Page([.. page]);
    }

    private void Fill()
    {
        var all = x.S.AllHealth.ToList();
        var words = _query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var searched = all.Where(i => words.All(w => Text(i).Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
        var shown = Bar().Apply(searched, all);
        var cards = new StackPanel { Spacing = Space.L };
        if (shown.Count == 0)
        {
            cards.Children.Add(Card(Row(Icon("info", IconSize.M).Themed(TextElement.ForegroundProperty, all.Count == 0 ? SuccessMark : Muted),
                Txt(all.Count == 0 ? "Nothing to report." : "Nothing matches. Clear the search or filters.", TextSize.Body))));
        }

        foreach (var g in shown.GroupBy(i => i.Area))
        {
            // Rows are made only near the screen (Table.Virtual): every finding shows at first, guidelines too, and an area can have hundreds
            var fixes = g.Any(i => i.Fix != null);   // a column for the fix buttons only on a card that has one (a fixed width, so the rows line up)
            var rows = g.OrderByDescending(i => i.Finding.Warning).ThenBy(i => i.Subject, StringComparer.OrdinalIgnoreCase).Select(i => (Func<TableRow>)(() => IssueRow(i, fixes))).ToList();
            Col[] cols = [new Col("", "24"), Cols.Name("Name", "1.4*"), Cols.App(), new Col("Finding", "4*"), .. fixes ? [Cols.Button()] : Array.Empty<Col>()];
            cards.Children.Add(Section(g.Key switch { "Skills" => "sparkle", "Projects" => "folder", "Safety" => "eye_off", "Config files" => "settings", "Models" => "brain_circuit", _ => "puzzle_piece" }, $"{g.Key} · {g.Count():N0}",
                Table.Virtual(cols, rows)));
        }

        _list.Content = cards;
    }

    private TableRow IssueRow(HealthIssue i, bool fixes)
    {
        Control[] cells =
        [
            Icon(i.Finding.Warning ? "warning" : "info", IconSize.S).Themed(TextElement.ForegroundProperty, i.Finding.Warning ? WarningMark : Muted),
            Txt(i.Subject, TextSize.Body, true), i.App == NoApp ? new Panel() : ItemDetail.AppLink(x, i.App, i.App), Txt(i.Finding.Text, TextSize.Description)
        ];
        return new TableRow(fixes ? [.. cells, FixButton(i)] : cells, i.Item is { } it ? () => x.Open(it) : i.Project is { } p ? () => x.Go("Project:" + p) : null);
    }

    private string Text(HealthIssue i) => $"{i.Subject} {x.AppName(i.App)} {i.Area} {i.Finding.Text}";
}
