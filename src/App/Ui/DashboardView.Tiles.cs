// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class DashboardView
{
    /// <summary>Label | stacked bar scaled to the largest row | count. Clickable when <paramref name="open"/> is set.</summary>
    private static Control Bar(Control label, (int N, string Key)[] segs, int total, int max, Action? open, string tip)
    {
        var bar = new Grid
        {
            Height = Sizes.Bar,
            ColumnSpacing = Space.Hair,
            VerticalAlignment = VerticalAlignment.Center
        };
        var col = 0;
        foreach (var (n, key) in segs.Where(s => s.N > 0))
        {
            bar.ColumnDefinitions.Add(new ColumnDefinition(n, GridUnitType.Star));
            bar.Children.Add(new Border().Themed(Border.BackgroundProperty, key).With(b => Grid.SetColumn(b, col++)));
        }
        if (max > total)
        {
            bar.ColumnDefinitions.Add(new ColumnDefinition(max - total, GridUnitType.Star));
        }

        var g = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions($"{Sizes.LabelColumn},*,{Sizes.NumberColumn}"),
            ColumnSpacing = Space.L,
            Background = Brushes.Transparent
        };
        g.Children.Add(label.With(l => l.VerticalAlignment = VerticalAlignment.Center));
        g.Children.Add(new Border
        {
            Child = bar,
            VerticalAlignment = VerticalAlignment.Center
        }.With(b => Grid.SetColumn(b, 1)));
        g.Children.Add(Txt(total.ToString("N0"), TextSize.Description, false, Muted).With(t =>
        {
            Grid.SetColumn(t, 2);
            t.HorizontalAlignment = HorizontalAlignment.Right;
            t.VerticalAlignment = VerticalAlignment.Center;
        }));
        ToolTip.SetTip(g, tip);
        // The same padding with or without a click, so a row that opens nothing ("Other") lines up with the others
        var row = new Border
        {
            CornerRadius = new CornerRadius(Radius.M),
            Padding = new Thickness(Space.S, Space.XS),
            Background = Brushes.Transparent,
            Child = g
        };
        if (open == null)
        {
            return row;
        }

        row.Cursor = Hand;
        row.Hover();
        row.PointerReleased += (_, _) => open();
        row.Keys(open);
        return row;
    }

    /// <summary>Skills, plugins and config files added, removed or edited since the scan before (saved between runs).</summary>
    private static Border Recent(Ctx x)
    {
        var c = x.S.Changes;
        var title = c.Since is { } since ? T.Get("dashboard.changes.since", ("time", since.Date == DateTime.Today ? since.ToString("HH:mm") : T.Date(since, "date.sortable"))) : T.Get("dashboard.changes");
        Control body;
        if (x.S.Checking)
        {
            title = T.Get("dashboard.changes");
            body = Busy.Status(T.Get("dashboard.changes.checking"), out _);   // the start shows the last scan: what changed since is known once the scan that checks it is done
        }
        else if (c.Since == null)
        {
            body = Txt(T.Get("dashboard.changes.first"), TextSize.Description, false, Muted);
        }
        else if (c.Changes.Count == 0)
        {
            body = Txt(T.Get("dashboard.changes.none"), TextSize.Description, false, Muted);
        }
        else
        {
            var rows = c.Changes.OrderBy(ch => ch.What).ThenBy(ch => ch.Name, StringComparer.OrdinalIgnoreCase).Take(12).Select(ch => new TableRow(
            [
                Chip(ChangeName(ch.What), ch.What switch { "Added" => SuccessMark, "Removed" => ErrorMark, _ => WarningMark }), Txt(ItemNames.Kind(ch.Kind), TextSize.TableCell, false, Muted),
                Txt(ch.Name, TextSize.Body, true), Txt(x.S.Def(ch.App)?.Name ?? ch.App, TextSize.TableCell, false, Muted), Txt(T.Said(ch.Detail), TextSize.TableCell, false, Muted)
            ], ch.What == "Removed" ? null : ch.Kind is "MCP server" or "LSP server" ? () => x.Go("Mcp") : ch.Kind == "Hook" ? () => x.Go("Hooks") : () => { if (x.S.Items.FirstOrDefault(i => i.Path == ch.Path && i.Name == ch.Name) is { } it) { x.Open(it); } }));
            body = new StackPanel
            {
                Spacing = Space.S,
                Children = { Table.Build([new Col("", "100"), new Col("", ".9*"), new Col(T.Get("column.name"), "1.6*"), new Col(T.Get("column.app"), "1.2*"), new Col("", "1.6*")], rows) }
            };
            if (c.Changes.Count > 12)
            {
                ((StackPanel)body).Children.Add(Txt(T.Get("dashboard.changes.more", ("number", c.Changes.Count - 12)), TextSize.Description, false, Muted));
            }
        }
        return Section("arrow_sync", title, body).With(b => b.Name = ChangesName);
    }

    /// <summary>A value of <see cref="Services.Change.What"/>.</summary>
    private static string ChangeName(string what) => what switch
    {
        "Added" => T.Get("dashboard.change.added"),
        "Removed" => T.Get("dashboard.change.removed"),
        "Edited" => T.Get("dashboard.change.edited"),
        _ => what
    };

    private const string ChangesName = "dashboard-changes";

    /// <summary>Builds the Changes card and the last 7 days of a shown dashboard again, and nothing else (a check found the scan the same as the one shown); false when no dashboard is shown.</summary>
    public static bool ShowChanges(Control page, Ctx x)
    {
        if (page.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == ChangesName) is not { Parent: Panel panel } old)
        {
            return false;
        }

        panel.Children[panel.Children.IndexOf(old)] = Recent(x);
        page.GetVisualDescendants().OfType<WeekCard>().FirstOrDefault()?.Draw();
        return true;
    }
}
