// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Usage page: tokens and estimated cost across every app with readable logs (<see cref="UsageReport"/>) for the last 7, 30 or 90 days: totals, a per-day chart stacked by app,
/// a table by app (a row opens the app page) and by model. Read in the background once per scan and period.
/// </summary>
internal partial class UsageView(Ctx x)
{
    // App id → its chart slot: taken the first time the app shows (largest first) and kept, so changing the period never repaints an app
    private int _days = 30;
    private object? _scan;
    private int _cachedDays;
    private Use? _last;
    private ContentControl _host = new();
    private readonly HashSet<string> _linesOff = LinesCard.DefaultOff();   // Lines changed: kinds not counted (code only at first)
    private readonly HashSet<string> _effortOff = [];   // Effort: models the card's menu leaves out

    /// <summary>The page was left: new controls for the next visit, so nothing here keeps the old page in memory (see <see cref="ItemBrowser.Leave"/>).</summary>
    public void Leave()
    {
        _host = new();
        _providers?.Release();
        _providers = null;
    }

    public Control Build()
    {
        if (!ReferenceEquals(_scan, x.S.Items) || _cachedDays != _days)
        {
            _scan = x.S.Items;
            _cachedDays = _days;
            _last = null;
        }
        var head = Head();
        head.Children.Add(H1("Usage"));
        var intro = Txt("Tokens and estimated cost from the session logs of every app that keeps them. Cost is the app's own figure where its log has one, else an estimate from list prices; edit prices on the Models page.", TextSize.Description, false, Muted);
        var bar = Row(ProviderMenu(), Period());
        if (_last != null)
        {
            _host.Content = Filtered(_last);
        }
        else
        {
            var defs = x.ShownDefs;
            var projects = x.S.Projects.ToList();
            var days = _days;
            var since = DateTime.Today.AddDays(1 - days);
            var history = x.Limits?.History;
            Busy.Into(_host, "Calculating usage from the logs…", ct =>
            {
                var apps = UsageReport.Compute(defs, projects, since, ct, x.Archive);
                var providers = ProviderUse.For(apps, x.Routes(), ModelCatalog.Load());
                return new Use(apps, history?.Daily(DateOnly.FromDateTime(since), DateOnly.FromDateTime(DateTime.Today)) ?? [], providers, providers.Costs(apps));
            }, r =>
            {
                if (days == _days)
                {
                    _last = r;
                }

                return Filtered(r);
            });
        }

        return Page(head, new Border { MinHeight = Theme.InputHeight, Child = intro.With(t => t.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center) }, bar.With(b => b.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left), _host.Free());   // as tall as an intro with its ⓘ
    }

    /// <summary>The period of everything below (90, 30 or 7 days, 30 at first): above the totals it sets, so the page reads top to bottom.</summary>
    private Control Period() => Segmented([("90 days", "90"), ("30 days", "30"), ("7 days", "7")], _days.ToString(), v =>
    {
        _days = int.Parse(v);
        _host = new();   // a read still running for the old period draws into the control left behind
        x.Refresh();
    }).With(s => s.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left);

    /// <summary>The per-day chart's card: the legend (or what there is to say), then the bars. Its period is the page's.</summary>
    private static Border Days(Control legend, Control? bars = null, bool kept = false)
    {
        var sp = new StackPanel { Spacing = Space.L, Children = { legend } };
        if (bars != null)
        {
            sp.Children.Add(bars);
        }

        if (kept)
        {
            sp.Children.Add(Txt(DayBars.KeptNote, TextSize.Description, false, Muted));
        }

        return Section("board", "By day", sp);
    }

    /// <summary>"When you work": tokens by hour of day for each weekday, an average day of the period (30 or 7 days, like the chart above).</summary>
    private Border Rhythm(List<AppUsage> all)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var days = UsageHours.ByWeekday(all.SelectMany(a => a.Result.Hours ?? []), today.AddDays(1 - _days), today);
        Control body = days.Any(d => d.Any(v => v > 0))
            ? WorkHours.Build(days)
            : Txt("No hourly use yet in this period.", TextSize.Description, false, Muted);
        var note = Txt($"Tokens by hour of day on an average day of the last {_days} days (local time), all weekdays on the same scale. Hover a weekday for its busiest hour.", TextSize.Description, false, Muted);
        return Section("weather_sunny", "When you work", new StackPanel { Spacing = Space.L, Children = { body, note } });
    }

    /// <summary>The cards of apps that keep no token counts, from their limit readings (<see cref="ReadingsCard"/>): those with a reading in the period.</summary>
    private IEnumerable<Control> ReadingCards(List<AppUsage> apps, Dictionary<string, ReadingDays> readings) =>
        x.ShownApps.Where(a => apps.All(u => u.App.Id != a.Id) && readings.TryGetValue(a.Id, out var r) && r.Days.Count > 0)
            .Select(a => x.S.Def(a.Id)).OfType<Models.AppDefinition>().Where(d => !UsageStats.Supports(d))   // an app with readable logs that was idle has no card
            .Select(d => ReadingsCard.Build(x, d, readings[d.Id], _days));

    private Control Show(List<AppUsage> apps, Dictionary<string, ReadingDays> readings)
    {
        if (apps.Count == 0)
        {
            var empty = new StackPanel { Spacing = Space.XL };
            empty.Children.Add(Days(Txt("No usage in this period. Apps that keep session logs (Claude Code, Codex, OpenCode and others) show up here.", TextSize.Description, false, Muted)));
            empty.Children.AddRange(ReadingCards(apps, readings));
            return empty;
        }

        var all = apps.SelectMany(a => a.Result.Buckets).ToList();
        var cost = AppUsage.CostOf(all);
        var tiles = new WrapPanel();
        void Tile(string label, string value) => tiles.Children.Add(UsageCard.Stat(label, value).With(s => s.Margin = new Thickness(0, 0, Space.L, Space.L)));
        Tile("Input", UsageCard.Fmt(all.Sum(b => b.Input)));
        Tile("Output", UsageCard.Fmt(all.Sum(b => b.Output)));
        Tile("Cache read", UsageCard.Fmt(all.Sum(b => b.CacheRead)));
        if (cost is { } c)
        {
            Tile("Est. cost", UsageCard.Money(c));
        }

        if (all.Sum(b => b.WebSearches) is > 0 and var searches)
        {
            Tile("Web searches", searches.ToString("N0"));
        }

        Tile("Sessions", apps.Sum(a => a.Result.Sessions).ToString("N0"));

        var keys = RankKeys([.. apps.Select(a => (double)a.Tokens)]);   // the app with the most tokens in color 1
        var own = Enumerable.Range(0, apps.Count).Where(i => keys[i] != Muted).ToList();   // apps with a color of their own; the rest are "Other"
        string[] series = [.. own.Select(i => keys[i]), .. own.Count < apps.Count ? [Muted] : Array.Empty<string>()];
        var legend = new WrapPanel();
        foreach (var (name, key) in own.Select(i => (apps[i].App.Name, keys[i])).Append(("Other", Muted)).Take(series.Length))
        {
            legend.Children.Add(DotText(name, key).With(s => s.Margin = new Thickness(0, 0, Space.XL, 0)));
        }

        var bars = new List<(DateOnly Day, double[] Parts, string Tip)>();
        var kept = new HashSet<DateOnly>();   // days only the archive has (see UsageArchive)
        var today = DateOnly.FromDateTime(DateTime.Today);
        for (var d = today.AddDays(1 - _days); d <= today; d = d.AddDays(1))
        {
            var parts = new double[series.Length];
            var lines = new List<string>();
            bool fromLogs = false, fromArchive = false;
            for (var i = 0; i < apps.Count; i++)
            {
                var t = apps[i].Result.Buckets.Where(b => b.Day == d).Sum(b => b.Input + b.Output + b.CacheWrite);
                parts[own.IndexOf(i) is >= 0 and var k ? k : own.Count] += t;
                if (t > 0)
                {
                    lines.Add($"{apps[i].App.Name} {UsageCard.Fmt(t)}");
                    var archived = apps[i].Result.Archived?.Contains(d) == true;
                    fromArchive |= archived;
                    fromLogs |= !archived;
                }
            }

            if (fromArchive && !fromLogs)
            {
                kept.Add(d);
                lines.Add(DayBars.KeptTip);
            }

            bars.Add((d, parts, d.ToString("yyyy-MM-dd") + (lines.Count > 0 ? "\n" + string.Join("\n", lines) : "\nNo usage")));
        }

        var chart = bars.Max(b => b.Parts.Sum()) > 0 ? Days(legend, DayBars.Build(bars, series, archived: kept), kept.Count > 0) : Days(Txt("No tokens in this period.", TextSize.Description, false, Muted));

        var appRows = apps.Select(a => new TableRow(
        [
            AppName(a.App.Logo, a.App.Category, a.App.Name, Sizes.LogoS), Txt(UsageCard.Fmt(a.Tokens), TextSize.TableCell), Txt(UsageCard.Fmt(a.Result.Buckets.Sum(b => b.CacheRead)), TextSize.TableCell),
            Txt(a.Cost is { } m ? UsageCard.Money(m) : "–", TextSize.TableCell), Txt(a.Result.Sessions.ToString("N0"), TextSize.TableCell)
        ], () => x.Go("Usage:" + a.App.Id)));
        var modelRows = all.GroupBy(b => b.Model).Select(g => (Name: g.Key, Tok: g.Sum(b => b.Input + b.Output + b.CacheWrite), Read: g.Sum(b => b.CacheRead), Cost: AppUsage.CostOf(g)))
            .OrderByDescending(m => m.Tok).Take(10)
            .Select(m => new TableRow([UsageCard.ModelName(m.Name), Txt(UsageCard.Fmt(m.Tok), TextSize.TableCell), Txt(UsageCard.Fmt(m.Read), TextSize.TableCell), Txt(m.Cost is { } v ? UsageCard.Money(v) : "–", TextSize.TableCell)], () => x.Go(UsageCard.ModelRoute(m.Name))));

        var data = ModelCatalog.Load().Updated;
        var stale = ModelDataUpdate.Stale(data, DateTime.UtcNow)
            ? $" Prices are from model data of {data}, over {ModelDataUpdate.StaleAfter.Days} days old: turn on Settings › Updates, or update AI Stackprint, for newer prices."
            : "";
        var note = Txt("Tokens are input, output and cache writes; cache reads are counted apart. Models without a price are left out of the cost; a model row opens it on the Models page, to add or change its price." + stale, TextSize.Description, false, Muted);
        var page = new StackPanel
        {
            Spacing = Space.XL,
            Children =
            {
                tiles, chart, LinesCard.Build(x, apps, _days, _linesOff, x.Refresh), Rhythm(apps), Where(apps),
                Section("data_pie", "By app", Table.Build([new Col("App", "2*"), new Col("Tokens", "1*", true), new Col("Cache read", "1*", true), new Col("Est. cost", "1*", true), new Col("Sessions", "1*", true)], appRows)),
                Section("brain_circuit", "By model", Table.Build([new Col("Model", "2*"), new Col("Tokens", "1*", true), new Col("Cache read", "1*", true), new Col("Est. cost", "1*", true)], modelRows)),
                note
            }
        };
        if (EffortCard.Build("Effort", all, _days, _effortOff) is { } effort)
        {
            page.Children.Insert(page.Children.Count - 1, effort);   // after By model: the same models, by how hard they were asked to work
        }

        page.Children.InsertRange(2, ReadingCards(apps, readings));   // under By day: the same days, for apps that keep no token counts
        return page;
    }
}
