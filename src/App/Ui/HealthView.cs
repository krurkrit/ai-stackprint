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
    private const string Warning = "warn", Guideline = "guide", NoApp = "";   // the filter's values; shown with SeverityName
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
        LeaveUses();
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
        _bar.Add("filter.severity", _offSeverity, i => [i.Finding.Warning ? Warning : Guideline], SeverityName, vs => vs.OrderByDescending(v => v == Warning));
        _bar.Add("filter.area", _offAreas, i => [i.Area], AreaName);
        _bar.Add("filter.app", _offApps, i => [i.App], v => v == NoApp ? T.Get("filter.noApp") : x.AppName(v), vs => vs.OrderBy(v => v == NoApp).ThenBy(x.AppName, StringComparer.OrdinalIgnoreCase));
        return _bar;
    }

    public Control Build()
    {
        var head = Head();
        // What each area checks is behind the ⓘ next to the title (text above the findings drew the eye first)
        head.Children.Add(PageIntro.Titled(T.Get("health.title"), T.Get("health.about.title"),
            (T.Get("health.about.what"), T.Get("health.about.what.text")),
            (T.Get("health.area.safety"), T.Get("health.about.safety.text")),
            (T.Get("health.area.configs"), T.Get("health.about.configs.text")),
            (T.Get("health.area.models"), T.Get("health.about.models.text")),
            (T.Get("health.area.skills"), T.Get("health.about.skills.text")),
            (T.Get("health.area.plugins"), T.Get("health.about.pluginsUnused.text")),
            (T.Get("health.area.servers"), T.Get("health.about.servers.text")),
            (T.Get("health.area.projects"), T.Get("health.about.projects.text")),
            (T.Get("health.area.hooks"), T.Get("health.about.hooks.text"))));

        var page = new List<Control> { head };
        if (!x.S.HealthReady)
        {
            page.Add(Busy.Status(T.Get("health.checkingProjects"), out _));   // the projects' checks follow the scan; the page redraws when they are done
        }

        _box ??= SearchBox(T.Get("health.search")).With(b => b.Text = _query).OnPause(t =>
        {
            _query = t.Trim();
            Fill();
        });
        page.Add(Bar().Build(_box));
        ReadUses(page);
        Fill();
        page.Add(_list.Free());
        return Page([.. page]);
    }

    private void Fill()
    {
        var all = x.S.AllHealth.Concat(_fromUses).ToList();
        var words = _query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var searched = all.Where(i => words.All(w => Text(i).Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
        var shown = Bar().Apply(searched, all);
        var cards = new StackPanel { Spacing = Space.L };
        if (shown.Count == 0)
        {
            cards.Children.Add(Card(Row(Icon("info", IconSize.M).Themed(TextElement.ForegroundProperty, all.Count == 0 ? SuccessMark : Muted),
                Txt(all.Count == 0 ? T.Get("health.empty") : T.Get("common.noMatch"), TextSize.Body))));
        }

        foreach (var g in shown.GroupBy(i => i.Area))
        {
            // Rows are made only near the screen (Table.Virtual): every finding shows at first, guidelines too, and an area can have hundreds
            var fixes = g.Any(i => i.Fix != null);   // a column for the fix buttons only on a card that has one (a fixed width, so the rows line up)
            var rows = g.OrderByDescending(i => i.Finding.Warning).ThenBy(i => i.Subject, StringComparer.OrdinalIgnoreCase).Select(i => (Func<TableRow>)(() => IssueRow(i, fixes))).ToList();
            Col[] cols = [new Col("", "24"), Cols.Name(width: "1.4*"), Cols.App(), new Col(T.Get("health.column.finding"), "4*"), .. fixes ? [g.Key == UseFindings.HooksArea ? Cols.Buttons() : Cols.Button()] : Array.Empty<Col>()];
            cards.Children.Add(Section(g.Key switch { "Skills" => "sparkle", "Projects" => "folder", "Safety" => "eye_off", "Config files" => "settings", "Models" => "brain_circuit", UseFindings.HooksArea => "flash", UseFindings.ServersArea => "server", _ => "puzzle_piece" }, AreaName(g.Key) + $" · {g.Count():N0}",
                Table.Virtual(cols, rows)));
        }

        _list.Content = cards;
    }

    private TableRow IssueRow(HealthIssue i, bool fixes)
    {
        Control[] cells =
        [
            Icon(i.Finding.Warning ? "warning" : "info", IconSize.S).Themed(TextElement.ForegroundProperty, i.Finding.Warning ? WarningMark : Muted),
            i.Hook is { } h ? HookName(h) : Txt(Subject(i), TextSize.Body, true), i.App == NoApp ? new Panel() : ItemDetail.AppLink(x, i.App, i.App), FindingText(i)
        ];
        return new TableRow(fixes ? [.. cells, FixButton(i)] : cells, i.Item is { } it ? () => x.Open(it) : i.Project is { } p ? () => x.Go("Project:" + p) : i.Hook != null ? () => UseTabs.OpenHooks(x, i.Fix == UseFindings.ShowTime) : null);
    }

    private static string Subject(HealthIssue i) => i.Subject == Health.SkillList ? T.Get("health.skillList")
        : i.Servers.Count > 0 ? T.Get("common.servers", ("count", i.Servers.Count)) : i.Items.Count > 0 ? T.Get(i.Items[0].Kind == "Plugin" ? "common.plugins" : "common.skills", ("count", i.Items.Count)) : i.Subject;

    private string Text(HealthIssue i) => $"{Subject(i)} {x.AppName(i.App)} {AreaName(i.Area)} {T.Get(i.Finding.Text)} {i.Hook?.What} {string.Join(' ', i.Servers.Select(s => s.Name).Concat(i.Items.Select(p => p.Name)))}";

    private static string SeverityName(string severity) => severity == Warning ? T.Get("status.warning") : T.Get("health.guideline");

    /// <summary>The name on screen of a <see cref="HealthIssue.Area"/>.</summary>
    private static string AreaName(string area) => area switch
    {
        "Skills" => T.Get("health.area.skills"),
        "Plugins" => T.Get("health.area.plugins"),
        "Projects" => T.Get("health.area.projects"),
        "Safety" => T.Get("health.area.safety"),
        "Config files" => T.Get("health.area.configs"),
        "Models" => T.Get("health.area.models"),
        UseFindings.HooksArea => T.Get("health.area.hooks"),
        UseFindings.ServersArea => T.Get("health.area.servers"),
        _ => area
    };
}
