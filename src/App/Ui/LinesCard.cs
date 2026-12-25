// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Usage › Lines changed: the lines the agent added and removed in files (<see cref="LinesChanged"/>), for the page's period and the ticked kinds
/// (Code at first): a box per kind, totals, a bar per day, and tables by project and by session. Edits come with the usage the page already read.
/// </summary>
internal static class LinesCard
{
    /// <summary>The kinds that are off at first: only code is counted until the Kind menu adds the others.</summary>
    public static HashSet<string> DefaultOff() => [LineCount.Docs, LineCount.Config, LineCount.Other];

    public static Border Build(Ctx x, List<AppUsage> apps, int days, HashSet<string> off, Action changed)
    {
        var all = apps.SelectMany(a => (a.Result.Edits ?? []).Select(e => (App: a, Edit: e))).ToList();
        var on = LineCount.Kinds.Where(k => !off.Contains(k)).ToHashSet();
        var edits = LinesChanged.Of(all.Select(p => p.Edit), on);
        var kindMenu = new FilterMenu("Kind", () => [.. LinesChanged.ByKind(all.Select(p => p.Edit)).Select(k => (k.Kind, k.Kind, k.Total.Files))], off, changed);
        var body = new StackPanel { Spacing = Space.L };
        if (all.Count > 0)
        {
            body.Children.Add(Kinds(all.Select(p => p.Edit), off));   // with no edit at all, boxes and a menu of zeros say nothing
        }

        if (edits.Count == 0)
        {
            body.Children.Add(Txt(all.Count == 0 ? "No edits by an agent in this period." : "No edits of these kinds in this period.", TextSize.Description, false, Muted));
            body.Children.Add(Notes());
            return Section("code", "Lines changed", body, all.Count > 0 ? [kindMenu] : []);
        }

        var total = LinesChanged.Sum(edits);
        var cost = AppUsage.CostOf(apps.SelectMany(a => a.Result.Buckets));
        var tiles = new WrapPanel();
        void Tile(string label, string value) => tiles.Children.Add(UsageCard.Stat(label, value).With(s => s.Margin = new Thickness(0, 0, Space.L, Space.L)));
        Tile("Added", "+" + total.Added.ToString("N0"));
        Tile("Removed", "−" + total.Removed.ToString("N0"));
        Tile("Files touched", total.Files.ToString("N0"));
        if (LinesChanged.PerHundredAdded(cost, total.Added) is { } per)
        {
            Tile("Cost per 100 lines added", UsageCard.Money(per));
        }

        body.Children.Add(tiles);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var bars = LinesChanged.ByDay(edits, today.AddDays(1 - days), today)
            .Select(d => (d.Day, new double[] { d.Added, d.Removed }, $"{d.Day:yyyy-MM-dd}\n+{d.Added:N0} −{d.Removed:N0}")).ToList();
        body.Children.Add(LegendRow(Row(DotText("Added", SuccessMark), DotText("Removed", ErrorMark)), new Control()));
        body.Children.Add(DayBars.Build(bars, [SuccessMark, ErrorMark]));
        body.Children.Add(Notes());
        body.Children.Add(Title("By project", TextSize.Body));
        body.Children.Add(Table.Build([new Col("Project", "3*", Min: 120), new Col("Added", "*", true), new Col("Removed", "*", true), new Col("Files", "*", true),
                new Col("Est. cost", "*", true), new Col("Per 100 lines added", "2*", true)],
            [.. LinesChanged.ByProject(edits).Select(p =>
            {
                var c = AppUsage.CostOf(apps.SelectMany(a => a.Result.Buckets).Where(b => string.Equals(b.Project, p.Project, StringComparison.OrdinalIgnoreCase)));
                return new TableRow([Txt(p.Project, TextSize.TableCell), Plus(p.Total.Added), Minus(p.Total.Removed), Num(p.Total.Files.ToString("N0")),
                    Num(c is { } m ? UsageCard.Money(m) : "–"), Num(LinesChanged.PerHundredAdded(c, p.Total.Added) is { } v ? UsageCard.Money(v) : "–")]);
            })]));
        body.Children.Add(Title("By session", TextSize.Body));
        var spans = apps.SelectMany(a => a.Result.Spans ?? []).GroupBy(s => s.Path, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var appOf = all.GroupBy(p => p.Edit.Session, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().App.App, StringComparer.OrdinalIgnoreCase);
        var names = new SessionNames();
        body.Children.Add(Table.Build([new Col("Session", "2*", Min: 110), new Col("Project", "2*"), new Col("App", "2*"), new Col("Added", "*", true), new Col("Removed", "*", true),
                new Col("Files", "*", true), new Col("Tokens", "*", true)],
            [.. LinesChanged.BySession(edits).Take(20).Select(s =>
            {
                var span = spans.GetValueOrDefault(s.Session);
                var app = appOf[s.Session];
                return new TableRow([Txt(names.Of(s.Session) ?? (span is { } sp ? sp.Start.ToString("MMM d HH:mm") : Path.GetFileNameWithoutExtension(s.Session)), TextSize.TableCell, false, Link),
                    Txt(s.Project, TextSize.TableCell), Txt(app.Name, TextSize.TableCell), Plus(s.Total.Added), Minus(s.Total.Removed), Num(s.Total.Files.ToString("N0")),
                    Num(span is { } t ? UsageCard.Fmt(t.Tokens) : "–")], () => x.OpenSession(app.Id, s.Session));
            })]));
        return Section("code", "Lines changed", body, kindMenu);
    }

    /// <summary>A box per kind with its own numbers; the ticked ones are outlined in the accent color.</summary>
    private static WrapPanel Kinds(IEnumerable<LineEdit> all, HashSet<string> off)
    {
        var row = new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.M };
        foreach (var (kind, t) in LinesChanged.ByKind(all))
        {
            var shown = !off.Contains(kind);
            row.Children.Add(new Border
            {
                BorderThickness = new Thickness(Stroke.Thin),
                CornerRadius = new CornerRadius(Radius.M),
                Padding = new Thickness(Space.L, Space.S),
                Child = new StackPanel { Spacing = Space.XXS, Children = { Txt(kind, TextSize.Description, shown, shown ? Text : Muted), Row(Plus(t.Added), Minus(t.Removed)) } }
            }.Themed(Border.BorderBrushProperty, shown ? Accent : BorderKey));
        }
        return row;
    }

    private static StackPanel Notes() => new()
    {
        Spacing = Space.XS,
        Children =
        {
            Txt("Lines the agent added and removed in files, from its successful edits in the session logs still on disk. Rejected or failed edits are not counted; your own edits and text in its replies are not seen.", TextSize.Description, false, Muted),
            Txt("Edits made with shell commands (sed, a script, cat > file) are not counted: the log has the command, not the change.", TextSize.Description, false, WarningKey)
        }
    };

    public static TextBlock Plus(int n) => Num("+" + n.ToString("N0"), SuccessText);

    public static TextBlock Minus(int n) => Num("−" + n.ToString("N0"), ErrorKey);

    private static TextBlock Num(string s, string key = Text) => Txt(s, TextSize.Description, false, key).With(t => t.HorizontalAlignment = HorizontalAlignment.Right);
}
