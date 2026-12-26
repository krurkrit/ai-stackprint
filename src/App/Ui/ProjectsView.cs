// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Projects page (the title over the projects in the side menu): every project side by side with its branch, last use, activity, sessions, tokens and
/// estimated cost of the period and its warnings, the most expensive first. Read once per visit and scan (<see cref="ProjectUse.All"/>).
/// </summary>
internal sealed class ProjectsView(Ctx x)
{
    private const int MostDays = 90, MostBars = 15;
    private const double BarWidth = 6, BarsHeight = 24;

    private sealed record Entry(string Path, bool Exists, GitDetails? Git, ProjectUse Use);

    private readonly HashSet<string> _offTags = [];
    private int _days = 30;
    private string _search = "";
    private (string Key, object Scan, Lazy<List<Entry>> Rows)? _read;

    /// <summary>The page was left: what it read is let go.</summary>
    public void Leave()
    {
        _read = null;
        _search = "";
    }

    public Control Build()
    {
        var head = Head();
        var add = Btn(T.Get("projects.add"), x.AddProject, true, "add");
        var actions = Row(Btn(T.Get("projects.find"), x.FindProjects, false, "search"), add);
        DockPanel.SetDock(actions, Dock.Right);
        head.Children.Add(actions);
        head.Children.Add(H1(T.Get("projects.title")));
        var intro = Txt(T.Get("projects.description"), TextSize.Description, false, Muted);
        if (x.S.Projects.Count == 0)
        {
            return Page(head, intro, Card(Txt(T.Get("projects.empty"), TextSize.Body)));
        }

        var body = new ContentControl();
        var rows = Rows();
        Busy.Into(body, T.Get("projects.reading"), _ => rows.Value, all => Show(body, all));
        return Page(head, intro, body);
    }

    private Lazy<List<Entry>> Rows()
    {
        var projects = x.S.Projects.ToList();
        var chosen = projects.ToDictionary(p => p, p => ProjectApps.For(x.S, p));
        var key = string.Join('\n', projects.Select(p => p + "|" + string.Join('|', chosen[p].Order(StringComparer.Ordinal))));
        if (_read is { } had && had.Key == key && ReferenceEquals(had.Scan, x.S.Items))
        {
            return had.Rows;
        }

        var defs = x.S.Defs.Concat(x.S.Accounts).Select(d => (Def: d, For: (IReadOnlySet<string>?)projects.Where(p => chosen[p].Contains(d.AccountOf ?? d.Id)).ToHashSet())).Where(d => d.For!.Count > 0).ToList();
        var archive = x.Archive;
        var rows = new Lazy<List<Entry>>(() =>
        {
            var use = ProjectUse.All(projects, defs, projects, DateTime.Today.AddDays(1 - MostDays), CancellationToken.None, archive);
            return projects.ConvertAll(p => new Entry(p, Directory.Exists(p), Directory.Exists(p) ? GitDetails.Read(p) : null, use[p]));
        });
        _read = (key, x.S.Items, rows);
        return rows;
    }

    private StackPanel Show(ContentControl body, List<Entry> all)
    {
        var table = new ContentControl();
        var search = SearchBox(T.Get("projects.search"));
        search.MinWidth = Widths.Search;
        search.Text = _search;
        var tags = all.SelectMany(r => Tagged(r.Path)).GroupBy(t => t).ToDictionary(g => g.Key, g => g.Count());
        KeepOffered(_offTags, tags.Keys);
        FilterMenu? menu = null;
        void Fill()
        {
            menu?.Update(tags.Count);
            table.Content = List(all);
        }

        var right = new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.M, HorizontalAlignment = HorizontalAlignment.Right };
        if (tags.Count > 1)
        {
            menu = new FilterMenu(T.Get("common.tag"), () => [.. Tags.FilterOrder(tags.Keys).Select(t => (t, TagUi.Name(t), tags[t]))], _offTags, Fill);
            right.Children.Add(menu);
        }

        right.Children.Add(Segmented([.. new[] { 90, 30, 7 }.Select(d => (T.Get("common.days", ("count", d)), d.ToString()))], _days.ToString(), v =>
        {
            _days = int.Parse(v);
            body.Content = Show(body, all);
        }));
        search.TextChanged += (_, _) => _search = search.Text ?? "";
        search.OnPause(_ => Fill());
        Fill();
        return new StackPanel { Spacing = Space.L, Children = { new ToolbarPanel { Children = { search, right } }, table } };
    }

    private IEnumerable<string> Tagged(string project) => Tags.FilterValues(x.S.Tags, Tags.ProjectKey(project));

    private Border List(List<Entry> all)
    {
        var words = _search.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var first = DateOnly.FromDateTime(DateTime.Today).AddDays(1 - _days);
        var shown = all.Where(r => Tagged(r.Path).Any(t => !_offTags.Contains(t)) && words.All(w => $"{r.Path} {r.Git?.Repo.Branch} {string.Join(' ', Tagged(r.Path))}".Contains(w, StringComparison.CurrentCultureIgnoreCase)))
            .Select(r => (Row: r, Use: r.Use.Since(first))).Select(r => (r.Row, r.Use, Buckets: r.Use.Buckets.ToList()))
            .Select(r => (r.Row, r.Use, Bars: Bars(r.Buckets, first), Tokens: ProjectUse.TokensOf(r.Buckets), Cost: AppUsage.CostOf(r.Buckets)))
            .OrderByDescending(r => r.Cost ?? 0).ThenByDescending(r => r.Tokens).ThenBy(r => Ctx.ProjectName(r.Row.Path), StringComparer.OrdinalIgnoreCase).ToList();
        var top = shown.SelectMany(r => r.Bars).DefaultIfEmpty().Max();   // one scale for every project, so the rows compare
        Col[] cols = [Cols.Name(T.Get("projects.column.project")), new(T.Get("projects.column.branch"), "1.4*", Min: 90), Cols.Fixed(T.Get("projects.column.lastUsed"), Widths.ColRestore), Cols.Fixed(T.Get("projects.column.activity"), Widths.ColRestore), Cols.Count(T.Get("projects.column.sessions")), Cols.Count(T.Get("projects.column.tokens")), Cols.Count(T.Get("projects.column.cost")), Cols.Fixed("", Space.S), Cols.Fixed(T.Get("projects.column.health"), Widths.ColRestore)];
        var rows = shown.Select(r => new TableRow(
        [
            Name(r.Row), Branch(r.Row), Last(r.Row), r.Tokens > 0 ? Activity(r.Bars, top) : Txt("–", TextSize.TableCell, false, Muted), Txt(r.Use.Sessions.Count > 0 ? r.Use.Sessions.Count.ToString("N0") : "–", TextSize.TableCell),
            Txt(r.Tokens > 0 ? UsageCard.Fmt(r.Tokens) : "–", TextSize.TableCell), Txt(r.Cost is { } c ? UsageCard.Money(c) : "–", TextSize.TableCell), new Panel(), Health(r.Row)
        ], () => x.Go("Project:" + r.Row.Path)));
        return Card(Table.Scrollable(Table.Build(cols, rows, T.Get("projects.noMatch")), Table.MinWidth(cols)));
    }

    private Control Name(Entry r)
    {
        var name = Txt(Ctx.ProjectName(r.Path), TextSize.TableCell, true);
        ToolTip.SetTip(name, r.Path);
        return TagUi.WithTags(name, Tags.Of(x.S.Tags, Tags.ProjectKey(r.Path)));
    }

    private static TextBlock Branch(Entry r) =>
        !r.Exists ? Txt(T.Get("projects.folderNotFound"), TextSize.TableCell, false, WarningKey)
        : r.Git == null ? Txt(T.Get("projects.noGit"), TextSize.TableCell, false, Muted)
        : r.Git.Repo.Branch is { } branch ? Txt(branch, TextSize.TableCell) : Txt(T.Get("projects.detachedHead"), TextSize.TableCell, false, Muted);

    /// <summary>When its last session ended, whatever the period shown; "–" when none did in the 90 days read.</summary>
    private static TextBlock Last(Entry r) => r.Use.Sessions.Count > 0 ? Txt(TimeText.Of(r.Use.Sessions.Max(s => s.End)), TextSize.TableCell) : Txt("–", TextSize.TableCell, false, Muted);

    /// <summary>The tokens of the period in at most <see cref="MostBars"/> equal steps: a day each in a week, more in a longer period.</summary>
    private long[] Bars(List<UsageBucket> buckets, DateOnly first)
    {
        var step = Math.Max(1, _days / MostBars);
        var bars = new long[(_days + step - 1) / step];
        foreach (var b in buckets)
        {
            bars[Math.Clamp((b.Day.DayNumber - first.DayNumber) / step, 0, bars.Length - 1)] += ProjectUse.TokensOf([b]);
        }

        return bars;
    }

    private StackPanel Activity(long[] bars, long top)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Space.XXS, Height = BarsHeight, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Background = Avalonia.Media.Brushes.Transparent };
        foreach (var b in bars)
        {
            row.Children.Add(new Border { Width = BarWidth, Height = b > 0 ? Math.Max(2, BarsHeight * b / top) : 0, VerticalAlignment = VerticalAlignment.Bottom }.Themed(Border.BackgroundProperty, Accent));
        }

        var step = Math.Max(1, _days / MostBars);
        ToolTip.SetTip(row, step == 1 ? T.Get("projects.activity.perDay", ("days", _days)) : T.Get("projects.activity.perDays", ("step", step), ("days", _days)));
        return row;
    }

    /// <summary>The warnings of the project's checks for the apps it uses, as on its own page; the checks follow the scan.</summary>
    private Control Health(Entry r)
    {
        if (!r.Exists)
        {
            return Txt("–", TextSize.TableCell, false, Muted);
        }

        if (x.S.ProjectHealth is not { } found)
        {
            return Txt(T.Get("common.checking"), TextSize.TableCell, false, Muted);
        }

        var chosen = ProjectApps.For(x.S, r.Path);
        var n = found.Count(i => i.Project == r.Path && i.Finding.Warning && ProjectApps.Uses(chosen, i.App, x.S));
        return n == 0 ? DotText(T.Get("health.none"), SuccessMark) : Row(Icon("warning", IconSize.S).Themed(TextElement.ForegroundProperty, WarningMark), Txt(T.Get("health.warnings", ("count", n)), TextSize.TableCell));
    }
}
