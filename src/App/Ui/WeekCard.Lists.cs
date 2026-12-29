// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Most used, New in Health, and Installed and removed. A click on a name opens its page.</summary>
internal sealed partial class WeekCard
{
    private const int MostRows = 3;       // projects, and installed or removed; the rest is a number
    private const int MostWarnings = 2;   // each takes two lines

    private Control[] Lists()
    {
        var first = WeekReport.First(UseCells.Today);
        ContentControl used = new(), health = new();
        var record = WeekRecord.Load(WeekRecord.File);
        health.Content = Health(record, [], first);
        _show = () =>
        {
            var logs = _x.Uses.ByApp!;
            var hooks = UseFindings.Hooks(UseMatch.Hooks(_x.S.Hooks, logs).Hooks, UseCells.Today).Where(i => i.Finding.Warning).ToList();
            if (!_x.Uses.Reading)
            {
                WeekRecord.NoteWarnings(WeekRecord.File, WeekRecord.Logs, hooks, UseCells.Today);
            }

            health.Content = Health(WeekRecord.Load(WeekRecord.File), hooks, first);
            used.Content = MostUsed(logs, first);
        };
        var reading = new ContentControl();
        used.Content = reading;
        _x.Uses.Read(reading, _show);
        return [Column("week.mostUsed", used), Column("week.newHealth", health), Column("week.changes", Changes(record, first))];
    }

    /// <summary>The two skills, the server and the agent used most: counts of different kinds say little beside each other, so each kind has its own rows.</summary>
    private StackPanel MostUsed(Dictionary<string, ItemUses> logs, DateOnly first)
    {
        var rows = new StackPanel { Spacing = Space.M };
        var all = new List<UseHistory>();
        void Add<TItem>(Dictionary<TItem, UseHistory> uses, int most, string icon, Func<TItem, (string Name, string Where)> of, Func<TItem, Action> open, string count) where TItem : notnull
        {
            var each = uses.DistinctBy(u => of(u.Key)).Where(u => u.Value.Known).ToList();
            all.AddRange(each.Select(u => u.Value));
            foreach (var (item, use) in each.Where(u => u.Value.Count(first) > 0).OrderByDescending(u => u.Value.Count(first)).Take(most))
            {
                var tip = $"{of(item).Name}\n{(use.Estimate ? UseCard.Number(use.Count(first), true) : T.Get(count, ("count", use.Count(first))))}";
                rows.Children.Add(Line(Icon(icon, IconSize.XS).Themed(TextElement.ForegroundProperty, Muted), Link(of(item).Name, open(item), tip: tip), UseCard.Number(use.Count(first), use.Estimate)));
            }
        }

        Dictionary<Item, UseHistory> Of(string kind) => UseMatch.Items([.. _x.S.Items.Where(i => i.Kind == kind)], logs);
        Add(Of("Skill"), 2, "sparkle", i => (i.Name, i.App), i => () => _x.Open(i), "week.uses");
        Add(UseMatch.Servers(_x.S.Mcp, logs), 1, "server", s => (s.Name, s.File), _ => () => _x.Go("Mcp"), "week.calls");
        Add(Of("Agent"), 1, "bot", i => (i.Name, i.App), i => () => _x.Open(i), "week.uses");
        Add(Of("Command"), 0, "prompt", i => (i.Name, i.App), i => () => _x.Open(i), "week.uses");   // counted, not listed: most are skills too

        if (all.Count == 0)
        {
            return Figure("–", "", null, Note("week.mostUsed.none"));
        }

        var now = all.Count(u => u.Count(first) > 0);
        var start = first.AddDays(-WeekReport.Days);
        var before = all.Count(u => u.PerDay(start, first.AddDays(-1)).Any(n => n > 0));
        var compared = before > 0 && all.TrueForAll(u => u.From <= start);   // every log goes back the two weeks
        return Figure(now.ToString("N0"), T.Get("week.ofItems", ("count", all.Count)), compared ? Difference(now - before) : null, rows.Children.Count == 0 ? Note("week.mostUsed.none") : rows);
    }

    /// <summary>The warnings that came in the last seven days and are still there.</summary>
    private StackPanel Health(WeekRecord record, List<HealthIssue> fromLogs, DateOnly first)
    {
        var fresh = _x.S.AllHealth.Where(i => i.Finding.Warning).Concat(fromLogs).Where(i => record.IsNew(i, first)).ToList();
        var whole = record.CheckedSince(WeekRecord.Scan) is { } since && since <= first;
        if (fresh.Count == 0)
        {
            return whole ? Figure("0", T.Get("week.warnings", ("count", 0)), null, Note("week.newHealth.none")) : Figure("–", "", null, Note("week.newHealth.first"));
        }

        var rows = new StackPanel { Spacing = Space.M };
        foreach (var i in fresh.Take(MostWarnings))
        {
            var subject = i.Hook is { } hook ? $"{hook.EventLabel} · {hook.What}" : i.Subject;
            var text = new StackPanel { Children = { Cut(Small(T.Get(i.Finding.Text)), subject.Length > 0 ? 1 : 2) } };
            if (subject.Length > 0)
            {
                text.Children.Insert(0, Cut(Txt(subject, TextSize.Body), 1));
            }

            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = Space.M };
            row.Children.Add(Icon("warning", IconSize.S).Themed(TextElement.ForegroundProperty, WarningKey).With(c => c.VerticalAlignment = VerticalAlignment.Top));
            Grid.SetColumn(text, 1);
            row.Children.Add(text);
            rows.Children.Add(row);
        }

        More(rows, fresh.Count, MostWarnings);
        rows.Children.Add(Link(T.Get("week.openHealth"), () => _x.Go("Health"), Accent));
        return Figure(fresh.Count.ToString("N0"), T.Get("week.warnings", ("count", fresh.Count)), null, rows);
    }

    private StackPanel Changes(WeekRecord record, DateOnly first)
    {
        var changes = record.Changes(first);
        if (changes.Count == 0)
        {
            return record.Since is { } since && since <= first ? Figure("0", T.Get("week.installed"), null, Note("week.changes.none")) : Figure("–", "", null, Note("week.changes.first"));
        }

        var rows = new StackPanel { Spacing = Space.M };
        foreach (var c in changes.Take(MostRows))
        {
            var added = c.What == "Added";
            var sign = Icon(added ? "add" : "subtract", IconSize.XS).Themed(TextElement.ForegroundProperty, added ? SuccessKey : ErrorKey);
            ToolTip.SetTip(sign, T.Get(added ? "dashboard.change.added" : "dashboard.change.removed"));
            var when = c.Day == UseCells.Today ? T.Get("date.today") : T.Date(c.Day.ToDateTime(TimeOnly.MinValue), "date.weekdayOnly");
            rows.Children.Add(Line(sign, Link(c.Name, added ? Opens(c) : null, tip: $"{c.Name}\n{ItemNames.Kind(c.Kind)} · {_x.AppName(c.App)}"), when));
        }

        More(rows, changes.Count, MostRows);
        var installed = changes.Count(c => c.What == "Added");
        var removed = changes.Count - installed;
        return Figure(installed.ToString("N0"), T.Get("week.installed"), removed == 0 ? null : T.Get("week.removed", ("number", removed.ToString("N0"))), rows);
    }

    /// <summary>Null when it is not in the last scan (any more).</summary>
    private Action? Opens(WeekRecord.Entry c) => c.Kind switch
    {
        "MCP server" or "LSP server" => () => _x.Go("Mcp"),
        "Hook" => () => _x.Go("Hooks"),
        _ => _x.S.Items.Find(i => i.Kind == c.Kind && i.Path == c.Path && i.Name == c.Name) is { } item ? () => _x.Open(item) : null
    };

    private static void More(StackPanel host, int count, int shown)
    {
        if (count > shown)
        {
            host.Children.Add(Small(T.Get("week.andMore", ("number", (count - shown).ToString("N0")))));
        }
    }

    private static TextBlock Note(string id) => Txt(T.Get(id), TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);

    private static TextBlock Cut(TextBlock t, int lines)
    {
        t.MaxLines = lines;
        t.TextWrapping = lines == 1 ? Avalonia.Media.TextWrapping.NoWrap : Avalonia.Media.TextWrapping.Wrap;
        t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
        ToolTip.SetTip(t, t.Text);
        return t;
    }

    /// <summary>An icon, a name (cut when long), and a value at the right.</summary>
    private static Grid Line(Control? icon, Control name, string value)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        if (icon != null)
        {
            icon.VerticalAlignment = VerticalAlignment.Center;
            icon.Margin = new Thickness(0, 0, Space.M, 0);
            row.Children.Add(icon);
        }

        var number = Small(value).With(t =>
        {
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Margin = new Thickness(Space.M, 0, 0, 0);
        });
        Grid.SetColumn(name, 1);
        Grid.SetColumn(number, 2);
        row.Children.Add(name);
        row.Children.Add(number);
        return row;
    }

    /// <summary>Reads as text until the pointer is on it: then the accent color says it opens something.</summary>
    private static Control Link(string name, Action? open, string key = W.Text, string? tip = null)
    {
        var text = Cut(Txt(name, TextSize.Body), 1).Themed(TextElement.ForegroundProperty, key).With(t => ToolTip.SetTip(t, tip ?? name));
        if (open == null)
        {
            return text;
        }

        var link = new Border { Background = Avalonia.Media.Brushes.Transparent, Cursor = Hand, HorizontalAlignment = HorizontalAlignment.Left, Child = text };
        link.PointerEntered += (_, _) => text.Themed(TextElement.ForegroundProperty, Accent);
        link.PointerExited += (_, _) => text.Themed(TextElement.ForegroundProperty, key);
        link.PointerReleased += (_, _) => open();
        link.Keys(open);
        return link;
    }
}
