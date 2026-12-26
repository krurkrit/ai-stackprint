// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Permissions page: what each agent may do without asking (<see cref="Permissions"/>, read with each scan): modes, allow / ask / deny rules, sandbox settings
/// and the hooks that guard tool calls, at every level. Totals on top, the tool bar (<see cref="FilterBar{T}"/>: search, App, Level, Project, Kind, Risk),
/// then one card per app. Read-only: a row opens its file. A second tab, Keys and sign-in, is in <c>PermissionsView.Keys.cs</c>.
/// </summary>
internal partial class PermissionsView(Ctx x)
{
    private string _query = "";
    private readonly HashSet<string> _offApps = [], _offLevels = [], _offProjects = [], _offKinds = [], _offRisks = [];
    private FilterBar<Permission>? _bar;
    private ContentControl _body = new();
    private TextBox? _box;

    /// <summary>The page was left: new controls for the next visit, so nothing here keeps the old page in memory (see <see cref="ItemBrowser.Leave"/>).</summary>
    public void Leave()
    {
        _body = new();
        _box = null;
        _bar?.Leave();
        LeaveKeys();
    }

    private FilterBar<Permission> Bar()
    {
        if (_bar != null)
        {
            return _bar;
        }

        _bar = new FilterBar<Permission>(() => _query, Fill, () =>
        {
            _query = "";
            _box?.Text = "";
        });
        _bar.Add("filter.app", _offApps, p => p.Apps, x.AppName, vs => vs.OrderBy(x.AppName, StringComparer.OrdinalIgnoreCase));
        _bar.Add("filter.level", _offLevels, p => [p.Level], Levels.Name, vs => Levels.Order.Where(vs.Contains));
        ProjectField.Add(_bar, _offProjects, p => p.Project);
        _bar.Add("filter.kind", _offKinds, p => [p.Kind], order: vs => Permissions.Kinds.Where(vs.Contains));
        _bar.Add("filter.risk", _offRisks, p => [p.Risk], order: vs => Permissions.Risks.Where(vs.Contains));
        return _bar;
    }

    public Control Build()
    {
        var all = x.S.Permissions;
        var head = Head();
        var health = Btn("Open in Health", () => x.Go("Health"), icon: "stethoscope");
        DockPanel.SetDock(health, Dock.Right);
        head.Children.Add(health);
        head.Children.Add(PageIntro.Titled("Permissions", "About permissions",
            ("What", "What agents do without asking. Rows open files."),
            ("Sources", "Each agent's settings at every level: modes, allow, ask and deny rules, sandbox settings."),
            ("Hooks", "Hooks that run before a tool and can block it."),
            ("Best effort", "Gemini CLI, Qwen Code, OpenCode and Zed are read best effort.")));
        _box ??= SearchBox("Search rule, app, note or file").With(b => b.Text = _query).OnPause(t =>
        {
            _query = t.Trim();
            Fill();
        });
        var bar = Bar().Build(_box);
        Fill();
        var rules = new StackPanel { Spacing = Space.L, Children = { Totals(all), bar, _body.Free() } };
        var keys = new ContentControl();
        if (_tab == Keys)
        {
            keys.Content = KeysPage();   // read only when the tab is open; opening it later reads it then
        }

        var tabs = new TabControl
        {
            ItemsSource = new[] { new TabItem { Header = "Rules", Content = rules }, new TabItem { Header = "Keys and sign-in", Content = keys } },
            SelectedIndex = _tab == Keys ? 1 : 0,
            Padding = new Thickness(0, Space.L, 0, 0)   // the panes share the page's left and right edges
        };
        tabs.SelectionChanged += (_, e) =>
        {
            if (e.Source != tabs)
            {
                return;   // a list inside a tab said it
            }

            _tab = tabs.SelectedIndex == 1 ? Keys : Rules;
            if (_tab == Keys && keys.Content == null)
            {
                keys.Content = KeysPage();
            }
        };
        return Page(head, tabs);
    }

    private static Control Totals(List<Permission> all)
    {
        var tiles = new WrapPanel();
        void Tile(string label, string value) => tiles.Children.Add(UsageCard.Stat(label, value).With(s => s.Margin = new Thickness(0, 0, Space.L, 0)));
        Tile("Apps that skip asking", all.Where(p => p.Risk == Permissions.Warning).SelectMany(p => p.Apps).Distinct().Count().ToString("N0"));
        ToolTip.SetTip(tiles.Children[0], "Apps that run something without asking");
        Tile("Allow rules", all.Count(p => p.Kind == "Allow").ToString("N0"));
        Tile("Deny rules", all.Count(p => p.Kind == "Deny").ToString("N0"));
        Tile("Guarding hooks", all.Count(p => p.Kind == "Hook").ToString("N0"));
        return tiles;
    }

    private void Fill()
    {
        var words = _query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var searched = x.S.Permissions.Where(p => words.All(w => Text(p).Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
        var shown = Bar().Apply(searched, x.S.Permissions);
        if (shown.Count == 0)
        {
            _body.Content = TableSurface(Table.Build(Columns(), [], x.S.Permissions.Count == 0
                ? "No permission settings or guard hooks." : "Nothing matches. Clear the search or filters."));
            return;
        }

        var cards = new StackPanel { Spacing = Space.L };
        foreach (var g in shown.GroupBy(p => p.Apps.FirstOrDefault() ?? "").OrderBy(g => x.AppName(g.Key), StringComparer.OrdinalIgnoreCase))
        {
            var rows = g.OrderBy(p => Array.IndexOf(Permissions.Kinds, p.Kind)).ThenBy(p => Levels.Rank(p.Level)).ThenBy(p => p.Rule, StringComparer.OrdinalIgnoreCase)
                .Select(p => new TableRow(
                [
                    KindCell(p),
                    RuleCell(p),
                    Level(p.Level, p.Project != null ? $"{Levels.Name(p.Level)} · {Ctx.ProjectName(p.Project)}" : null, p.LevelLabel),
                    SourceCell.For(x, null, g.Key, p.File),
                    IconBtn("open", "Open file", () => PathUtil.OpenFile(p.File))
                ])).ToList();
            var title = $"{x.AppName(g.Key)} · {ReadableLog.Plural(rows.Count, "rule")}";
            cards.Children.Add(Section("shield", title, Table.Build(Columns(), rows, "")));
        }

        _body.Content = cards;
    }

    private static Col[] Columns() => [Cols.Type("Kind"), new("Rule", "3*", Min: 160), Cols.Level(), new("File", "2*"), Cols.Action()];

    /// <summary>The kind, and after it the mark of a risky rule: a column of its own left a blank strip in front of every other row.</summary>
    private static Control KindCell(Permission p)
    {
        var kind = Txt(p.Kind, TextSize.Badge, true, p.Kind switch
        {
            "Allow" when p.Risk == Permissions.Warning => WarningKey,   // a risky allow is not good news: green next to the warning mark read as "fine"
            "Allow" => SuccessKey,
            "Deny" => ErrorKey,
            _ => Muted
        });
        return RiskMark(p.Risk) is { } mark ? Row(kind, mark) : kind;
    }

    private static Control? RiskMark(string risk) => risk switch
    {
        Permissions.Warning => Icon("warning", IconSize.S).Themed(TextElement.ForegroundProperty, WarningMark).With(i => ToolTip.SetTip(i, "Runs something without asking")),
        Permissions.Information => Icon("info", IconSize.S).Themed(TextElement.ForegroundProperty, Muted).With(i => ToolTip.SetTip(i, "Runs some things without asking")),
        _ => null
    };

    private static Control RuleCell(Permission p)
    {
        var rule = Mono(p.Rule).With(t =>
        {
            t.TextWrapping = Avalonia.Media.TextWrapping.Wrap;
            ToolTip.SetTip(t, p.Rule);
        });
        return p.Note == null ? rule : new StackPanel
        {
            Spacing = Space.XXS,
            Children = { rule, Txt(p.Note, TextSize.Description, false, p.Risk == Permissions.Warning ? WarningKey : Muted) }
        };
    }

    private string Text(Permission p) => $"{p.Kind} {p.Rule} {string.Join(" ", p.Apps.Select(x.AppName))} {p.Note} {p.File} {p.Level} {p.Project} {p.Risk}";
}
