// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The Sessions tab: every session of the project in the period, all its apps together, the last used first, with time in use, tokens and estimated cost.
/// A row opens the log viewer; its menu copies the command that resumes the session (<see cref="SessionResume"/>).
/// </summary>
internal partial class ProjectView
{
    private readonly HashSet<string> _sessionApps = [];   // ids of the apps that are off
    private int _sessionDays = UsageDays;
    private string _sessionSearch = "";

    private void ResetSessions()
    {
        _sessionApps.Clear();
        _sessionDays = UsageDays;
        _sessionSearch = "";
    }

    /// <summary>Puts the number of sessions of the period in the tab's title once the logs are read; without a number until then.</summary>
    private void CountSessions(TabItem tab, string project, IReadOnlySet<string> chosen) => Fire.Forget(CountSessionsAsync(tab, Use(project, chosen), _sessionDays));

    private static async Task CountSessionsAsync(TabItem tab, Lazy<ProjectUse> use, int days)
    {
        try
        {
            var count = await Task.Run(() => Last(use.Value, days).Sessions.Count);
            tab.Header = T.Get("project.tab.sessionsCount", ("number", count));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // the tab itself shows the error
    }

    private Border Sessions(string project, IReadOnlySet<string> chosen)
    {
        var body = new ContentControl();
        var use = Use(project, chosen);
        var defs = x.S.Defs.Concat(x.S.Accounts).GroupBy(d => d.Id).ToDictionary(g => g.Key, g => g.First());
        Busy.Into(body, T.Get("project.sessions.reading"), _ =>
        {
            var names = new SessionNames();
            return Last(use.Value, _sessionDays).Sessions.Select(s => (Session: s, Name: names.Of(s.Path), Resume: SessionResume.Command(s, defs.GetValueOrDefault(s.App)))).ToList();
        }, SessionList);
        var period = Segmented([(T.Get("common.days", ("count", 90)), "90"), (T.Get("common.days", ("count", 30)), "30"), (T.Get("common.days", ("count", 7)), "7")], _sessionDays.ToString(), v =>
        {
            _sessionDays = int.Parse(v);
            x.Refresh();
        });
        return Section("chat", T.Get("projects.column.sessions"), body, period);
    }

    private StackPanel SessionList(List<(ProjectSession Session, string? Name, string? Resume)> all)
    {
        var table = new ContentControl();
        var search = SearchBox(T.Get("project.sessions.search"));
        search.Width = Widths.Search;
        search.Text = _sessionSearch;
        var row = new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.M, Children = { search } };
        var apps = all.GroupBy(s => s.Session.App).Select(g => (Label: x.AppName(g.Key), Value: g.Key, Count: g.Count())).OrderBy(a => a.Label, StringComparer.OrdinalIgnoreCase).ToList();
        FilterMenu? filter = null;
        void Fill()
        {
            filter?.Update(apps.Count);
            table.Content = SessionTable(all, apps.Count > 1);
        }

        if (apps.Count > 1)
        {
            KeepOffered(_sessionApps, [.. apps.Select(a => a.Value)]);
            filter = new FilterMenu(T.Get("filter.app"), () => apps, _sessionApps, Fill);
            row.Children.Add(filter);
        }

        search.TextChanged += (_, _) => _sessionSearch = search.Text ?? "";
        search.OnPause(_ => Fill());
        Fill();
        return new StackPanel { Spacing = Space.L, Children = { row, table } };
    }

    private StackPanel SessionTable(List<(ProjectSession Session, string? Name, string? Resume)> all, bool filtered)
    {
        var words = _sessionSearch.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var shown = all.Where(s => (!filtered || !_sessionApps.Contains(s.Session.App))
            && words.All(w => $"{Named(s.Session, s.Name)} {s.Session.Worktree} {x.AppName(s.Session.App)}".Contains(w, StringComparison.CurrentCultureIgnoreCase))).ToList();
        var efforts = all.Exists(s => s.Session.Efforts is { Count: > 0 });   // a column of only "–" says nothing
        Col[] cols = [new(T.Get("project.column.session"), "3*", Min: 160), Cols.App(), Cols.Fixed(T.Get("projects.column.lastUsed"), Widths.ColRestore), .. efforts ? [Cols.Fixed(T.Get("effort.effort"), Widths.ColRestore)] : Array.Empty<Col>(), Cols.Fixed(T.Get("project.column.inUse"), Widths.ColStatus, true), Cols.Count(T.Get("projects.column.tokens")), Cols.Count(T.Get("projects.column.cost")), Cols.Action()];
        var table = Table.Build(cols, shown.Select(s => SessionRow(s.Session, s.Name, s.Resume, efforts)), all.Count == 0 ? T.Get("project.sessions.none", ("days", _sessionDays)) : T.Get("project.sessions.noMatch"), 40);
        var body = new StackPanel { Spacing = Space.L, Children = { table } };
        if (shown.Count > 0)
        {
            var sessions = shown.ConvertAll(s => s.Session);
            var cost = AppUsage.CostOf(sessions.SelectMany(s => s.Buckets));
            var (count, time, tokens) = (T.Get("common.sessions", ("count", shown.Count)), UsageView.Minutes(sessions.Sum(s => s.Minutes)), UsageCard.Fmt(sessions.Sum(s => s.Tokens)));
            var about = cost is { } c
                ? T.Get("project.sessions.countCost", ("sessions", count), ("time", time), ("tokens", tokens), ("cost", UsageCard.Money(c)))
                : T.Get("project.sessions.count", ("sessions", count), ("time", time), ("tokens", tokens));
            body.Children.Add(Txt(efforts ? about + " " + T.Get("project.sessions.arrow") : about, TextSize.Description, false, Muted));
        }

        return body;
    }

    /// <summary>What the app calls the session, else when it started.</summary>
    private static string Named(ProjectSession s, string? name) => name ?? T.Date(s.Start, "date.dayTime");

    private TableRow SessionRow(ProjectSession s, string? name, string? resume, bool efforts)
    {
        var title = new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.XXS, Children = { Txt(Named(s, name), TextSize.TableCell, false, Link).With(t => t.VerticalAlignment = VerticalAlignment.Center) } };
        if (s.End >= DateTime.Now.Subtract(LiveSessions.Recent))
        {
            title.Children.Add(Chip(T.Get("project.sessions.running"), SuccessMark).With(c => ToolTip.SetTip(c, T.Get("project.sessions.running.tip", ("minutes", LiveSessions.Recent.TotalMinutes.ToString("0"))))));
        }

        if (s.Worktree is { } tree)
        {
            title.Children.Add(Chip(T.Get("project.worktree", ("name", tree))));
        }

        Button? more = null;
        more = IconBtn("copy", T.Get("project.sessions.menu"), () => SessionMenu(s, resume).Open(more!));
        return new([title, Txt(x.AppName(s.App), TextSize.TableCell), Txt(TimeText.Of(s.End), TextSize.TableCell), .. efforts ? [EffortCard.Steps(s.Efforts)] : Array.Empty<Control>(), Txt(UsageView.Minutes(s.Minutes), TextSize.TableCell),
            Txt(UsageCard.Fmt(s.Tokens), TextSize.TableCell), Txt(s.Cost is { } c ? UsageCard.Money(c) : "–", TextSize.TableCell), more], () => x.OpenSession(s.App, s.Path), Menu: () => SessionMenu(s, resume));
    }

    /// <summary>A session's menu (its button, or a right-click on the row). Resume only copies the command: AI Stackprint never starts the session.</summary>
    private ContextMenu SessionMenu(ProjectSession s, string? resume)
    {
        var menu = new ContextMenu();
        void Add(string text, string icon, Action run)
        {
            var item = new MenuItem { Header = text, Icon = Icon(icon, IconSize.S) };
            item.Click += (_, _) => run();
            menu.Items.Add(item);
        }

        Add(T.Get("project.sessions.open"), "arrow_right", () => x.OpenSession(s.App, s.Path));
        if (resume != null)
        {
            Add(T.Get("project.sessions.copyResume"), "copy", () => Toast.Copy(x.Owner, resume, T.Get("toast.resumeCopied")));
        }

        if (SessionResume.Id(s.Path) is { } id)
        {
            Add(T.Get("project.sessions.copyId"), "prompt", () => Toast.Copy(x.Owner, id, T.Get("toast.sessionIdCopied")));
        }

        Add(T.Get("project.sessions.showFile"), "folder_open", () => PathUtil.OpenFolder(s.Path));
        return menu;
    }
}
