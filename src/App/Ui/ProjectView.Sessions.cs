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
            tab.Header = $"Sessions · {count:N0}";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // the tab itself shows the error
    }

    private Border Sessions(string project, IReadOnlySet<string> chosen)
    {
        var body = new ContentControl();
        var use = Use(project, chosen);
        var defs = x.S.Defs.Concat(x.S.Accounts).GroupBy(d => d.Id).ToDictionary(g => g.Key, g => g.First());
        Busy.Into(body, "Reading its sessions…", _ =>
        {
            var names = new SessionNames();
            return Last(use.Value, _sessionDays).Sessions.Select(s => (Session: s, Name: names.Of(s.Path), Resume: SessionResume.Command(s, defs.GetValueOrDefault(s.App)))).ToList();
        }, SessionList);
        var period = Segmented([("90 days", "90"), ("30 days", "30"), ("7 days", "7")], _sessionDays.ToString(), v =>
        {
            _sessionDays = int.Parse(v);
            x.Refresh();
        });
        return Section("chat", "Sessions", body, period);
    }

    private StackPanel SessionList(List<(ProjectSession Session, string? Name, string? Resume)> all)
    {
        var table = new ContentControl();
        var search = SearchBox("Search sessions");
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
            filter = new FilterMenu("App", () => apps, _sessionApps, Fill);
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
        Col[] cols = [new("Session", "3*", Min: 160), Cols.App(), Cols.Fixed("Last used", Widths.ColRestore), .. efforts ? [Cols.Fixed("Effort", Widths.ColRestore)] : Array.Empty<Col>(), Cols.Fixed("In use", Widths.ColStatus, true), Cols.Count("Tokens"), Cols.Count("Est. cost"), Cols.Action()];
        var table = Table.Build(cols, shown.Select(s => SessionRow(s.Session, s.Name, s.Resume, efforts)), all.Count == 0 ? $"No session of its apps in this project in the last {_sessionDays} days." : "No session matches.", 40);
        var body = new StackPanel { Spacing = Space.L, Children = { table } };
        if (shown.Count > 0)
        {
            var sessions = shown.ConvertAll(s => s.Session);
            var cost = AppUsage.CostOf(sessions.SelectMany(s => s.Buckets));
            body.Children.Add(Txt($"{shown.Count:N0} {(shown.Count == 1 ? "session" : "sessions")} · {UsageView.Minutes(sessions.Sum(s => s.Minutes))} · {UsageCard.Fmt(sessions.Sum(s => s.Tokens))} tokens"
                + (cost is { } c ? $" · {UsageCard.Money(c)}" : "") + ". Click a session to open it in the log viewer. Tokens and cost are of this period." + (efforts ? " An arrow: the effort level changed during the session." : ""), TextSize.Description, false, Muted));
        }

        return body;
    }

    /// <summary>What the app calls the session, else when it started.</summary>
    private static string Named(ProjectSession s, string? name) => name ?? s.Start.ToString("MMM d HH:mm");

    private TableRow SessionRow(ProjectSession s, string? name, string? resume, bool efforts)
    {
        var title = new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.XXS, Children = { Txt(Named(s, name), TextSize.TableCell, false, Link).With(t => t.VerticalAlignment = VerticalAlignment.Center) } };
        if (s.End >= DateTime.Now.Subtract(LiveSessions.Recent))
        {
            title.Children.Add(Chip("running", SuccessMark).With(c => ToolTip.SetTip(c, $"Its last reply is less than {LiveSessions.Recent.TotalMinutes:0} minutes old")));
        }

        if (s.Worktree is { } tree)
        {
            title.Children.Add(Chip("worktree " + tree));
        }

        Button? more = null;
        more = IconBtn("copy", "Resume, copy or show this session", () => SessionMenu(s, resume).Open(more!));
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

        Add("Open in the log viewer", "arrow_right", () => x.OpenSession(s.App, s.Path));
        if (resume != null)
        {
            Add("Copy resume command", "copy", () => Toast.Copy(x.Owner, resume, T.Get("toast.resumeCopied")));
        }

        if (SessionResume.Id(s.Path) is { } id)
        {
            Add("Copy session id", "prompt", () => Toast.Copy(x.Owner, id, T.Get("toast.sessionIdCopied")));
        }

        Add("Show the log file", "folder_open", () => PathUtil.OpenFolder(s.Path));
        return menu;
    }
}
