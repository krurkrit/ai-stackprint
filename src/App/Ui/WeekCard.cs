// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Runtime.CompilerServices;

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The Dashboard's "Last 7 days" in five columns, each a number, how it compares with the seven days before, and the names behind it: activity, projects,
/// what was used most, new Health warnings, and what was installed or removed. No total of tokens or cost: the Usage card above has them for the same days.
/// The logs are read after the scan, off the UI thread.
/// </summary>
internal sealed partial class WeekCard : Decorator
{
    // The last report of each window's state, shown at once while the logs are read again
    private static readonly ConditionalWeakTable<AppState, WeekReport> _last = [];

    private readonly Ctx _x;
    private Action? _show;

    public WeekCard(Ctx x)
    {
        _x = x;
        Draw();
    }

    /// <summary>Draws it again: the check at the start is done, so what changed is known.</summary>
    public void Draw()
    {
        LeaveUses();
        var legend = new ContentControl { Height = Ui.Theme.InputHeight, VerticalContentAlignment = VerticalAlignment.Center };   // on the line of the title
        Child = Section("calendar", T.Get("numbers.last7"), _x.S.Checking ? Busy.Status(T.Get("dashboard.changes.checking"), out _) : Columns(legend), legend);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        LeaveUses();
        base.OnDetachedFromVisualTree(e);
    }

    private void LeaveUses()
    {
        _x.Uses.Forget(_show);
        _show = null;
    }

    private WeekColumns Columns(ContentControl legend)
    {
        ContentControl activity = new(), projects = new();
        ReadFigures(activity, week =>
        {
            legend.Content = week.Before == null ? null : WeekBars.Legend();
            projects.Content = Projects(week);
            return Activity(week);
        });
        return new WeekColumns([Column("week.activity", activity), Column("week.projects", projects), .. Lists()]);
    }

    private void ReadFigures(ContentControl host, Func<WeekReport, Control> show)
    {
        var (defs, projects, archive, state) = (_x.ShownDefs, _x.S.Projects.ToList(), _x.Archive, _x.S);
        var day = DateTime.Today;
        WeekReport Read(CancellationToken ct)
        {
            var report = WeekReport.Of(UsageReport.Compute(defs, projects, day.AddDays(1 - WeekReport.ReadDays), ct, archive), DateOnly.FromDateTime(day));
            _last.AddOrUpdate(state, report);
            return report;
        }

        if (_last.TryGetValue(state, out var last) && last.Today == DateOnly.FromDateTime(day))
        {
            host.Content = show(last);
            Fire.Forget(Again());
        }
        else
        {
            Busy.Into(host, T.Get("usage.readingLogs"), Read, show);
        }

        async Task Again()
        {
            try
            {
                var report = await Task.Run(() => Read(default));
                host.Content = show(report);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { }   // the last report stays
        }
    }

    private static StackPanel Activity(WeekReport week)
    {
        var (now, before) = (week.Now, week.Before);
        var unit = T.Get("week.sessions", ("count", now.Sessions));
        if (now.Tokens == 0 && before == null)
        {
            return Figure("0", unit, null, Note("week.noUse"));
        }

        var days = T.Get("week.usedOn", ("days", now.Days), ("of", WeekReport.Days));
        return Figure(now.Sessions.ToString("N0"), unit, before == null ? days : $"{Difference(now.Sessions - before.Sessions)} · {days}", WeekBars.Build(week),
            Small(before == null ? T.Get("week.tokensByDay") : T.Get("week.tokensByDay.compared", ("difference", Share(now.Tokens, before.Tokens)))));
    }

    private static StackPanel Column(string title, Control body) => new() { Spacing = Space.S, Children = { Cut(Txt(T.Get(title), TextSize.Badge, true), 1), body } };

    /// <summary>A number with its unit, how it compares (the line is there without a text too, so the columns line up), and what is under it.</summary>
    private static StackPanel Figure(string value, string unit, string? note, params Control[] under)
    {
        var number = Title(value, TextSize.Title).With(t => Quiet(t, value));
        var word = Cut(Small(unit), 1).With(t =>
        {
            t.VerticalAlignment = VerticalAlignment.Bottom;
            t.Margin = new Thickness(Space.S, 0, 0, Space.XXS);
        });
        var sp = new StackPanel { Spacing = Space.S, Children = { new DockPanel { Children = { number, word } }, Cut(Small(note ?? " "), 1) } };
        sp.Children.AddRange(under);
        return sp;
    }

    private static TextBlock Small(string s) => Txt(s, TextSize.Description, false, Muted);

    /// <summary>"33% more", "12% less"; "same" under half a percent.</summary>
    internal static string Share(double now, double before)
    {
        var percent = (int)Math.Round(Math.Abs(now - before) / before * 100);
        return percent == 0 ? T.Get("week.same") : T.Get(now > before ? "week.percentMore" : "week.percentLess", ("percent", percent.ToString("N0")));
    }

    /// <summary>"4 more", "1 fewer", "same".</summary>
    internal static string Difference(int n) =>
        n == 0 ? T.Get("week.same") : T.Get(n > 0 ? "week.more" : "week.fewer", ("number", Math.Abs(n).ToString("N0")));
}
