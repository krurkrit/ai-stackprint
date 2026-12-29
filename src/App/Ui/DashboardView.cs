// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Overview: tiles that open their page, live limits, the last 7 days (<see cref="WeekCard"/>), skills and plugins by app and by author (a bar opens the list filtered to it),
/// what has a newer version (while the update check is on) and what changed since the scan before. The full app list is on the Apps page.
/// </summary>
internal static partial class DashboardView
{
    private const int TopAuthors = 10;

    public static Control Build(Ctx x)
    {
        var apps = x.ShownApps.ToList();
        var head = Head();
        head.Children.Add(H1(T.Get("dashboard.title")));

        // Apps by category (one part) beside Usage (the live limits, three parts); the kinds' tiles are in the "Apps" chart, Health has its page
        var tiles = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,3*"),
            ColumnSpacing = Space.XL
        };
        var usage = LimitsView.Strip(x);
        var categories = Categories(apps, () => x.Go("Apps"));   // as tall as Usage: the row stretches both
        Grid.SetColumn(usage, 1);
        tiles.Children.Add(categories);
        tiles.Children.Add(usage);

        var charts = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*"),
            ColumnSpacing = Space.XL
        };
        var left = new StackPanel
        {
            Spacing = Space.XL,
            Children = { Section("wrench_screwdriver", T.Get("dashboard.adds"), PluginContents(x)), Section("sparkle", T.Get("dashboard.skillsByApp"), ByApp(x, "Skill")) }
        };
        var right = new StackPanel { Spacing = Space.XL };
        if (Updates(x) is { } updates)
        {
            right.Children.Add(updates);   // only while the daily check is on, or a downloaded language has an update
        }

        right.Children.Add(Section("people", PluginsFirst(x) ? T.Get("dashboard.authors.pluginsFirst") : T.Get("dashboard.authors.skillsFirst"), ByAuthor(x)));
        right.Children.Add(Recent(x));
        Grid.SetColumn(right, 1);
        charts.Children.Add(left);
        charts.Children.Add(right);
        var stack = AppToolkits(x);
        var cards = new StackPanel { Spacing = Space.XL, Children = { tiles, new WeekCard(x), charts } };   // one gap between cards, down as across
        return Page([.. new[] { head, AccountsCard.Offer(x), stack, cards }.OfType<Control>()]);
    }

    /// <summary>Chart color of each level in a breakdown, by rank: the level with the most items in color 1.</summary>
    private static Dictionary<string, string> LevelRank(IEnumerable<string> levels)
    {
        var list = levels.ToList();
        var keys = RankKeys([.. Levels.Order.Select(l => (double)list.Count(v => v == l))]);
        return Levels.Order.Zip(keys).ToDictionary(t => t.First, t => t.Second);
    }

    /// <summary>One bar per app, stacked by level (highest first, colored by rank); click opens the list for that app.</summary>
    private static Control ByApp(Ctx x, string kind)
    {
        var groups = x.S.Items.Where(i => i.Kind == kind).GroupBy(i => i.App).OrderByDescending(g => g.Count()).ToList();
        if (groups.Count == 0)
        {
            return Txt(kind == "Skill" ? T.Get("library.skills.none") : T.Get("library.plugins.none"), TextSize.Description, false, Muted);
        }

        var max = groups.Max(g => g.Count());
        var keys = LevelRank(groups.SelectMany(g => g).Select(i => i.Level));   // the level with the most items in color 1
        var sp = new StackPanel { Spacing = Space.M };
        foreach (var g in groups)
        {
            var d = x.S.Def(g.Key);
            var segs = Levels.Order.Select(l => (g.Count(i => i.Level == l), keys[l])).ToArray();
            sp.Children.Add(Bar(AppName(d?.Logo, d?.Category ?? "custom", d?.Name ?? g.Key, Sizes.LogoS), segs, g.Count(), max, () => x.Browse(kind, g.Key, null),
                string.Join("\n", Levels.Order.Select(l => (l, n: g.Count(i => i.Level == l))).Where(t => t.n > 0).Select(t => $"{Levels.Name(t.l)}: {t.n}"))));
        }
        sp.Children.Add(new WrapPanel().With(w => { foreach (var l in Levels.Order.Where(l => groups.Any(g => g.Any(i => i.Level == l)))) { w.Children.Add(DotText(Levels.Name(l), keys[l]).With(t => t.Margin = new Thickness(0, Space.XS, Space.XL, 0))); } }));
        return sp;
    }

    /// <summary>
    /// Top authors of skills and plugins (stacked: skills, plugins), the rest as "Other". The author is the plugin manifest's author, the skill's author or
    /// metadata.author, else the plugin's marketplace; skills with none are "Local" (yours) or the app's name when they ship with it.
    /// </summary>
    /// <summary>More plugins than skills: plugins come first in the title, the legend and color 1 (the bigger part leads).</summary>
    private static bool PluginsFirst(Ctx x) => x.S.Items.Count(i => i.Kind == "Plugin") > x.S.Items.Count(i => i.Kind == "Skill");

    private static Control ByAuthor(Ctx x)
    {
        var items = x.S.Items.Where(i => i.Kind is "Skill" or "Plugin").ToList();
        var author = ItemAuthor.For(items);   // a plugin's skills count for the plugin's author
        if (items.Count == 0)
        {
            return Txt(T.Get("dashboard.authors.none"), TextSize.Description, false, Muted);
        }

        var groups = items.GroupBy(author).OrderByDescending(g => g.Count()).ToList();
        var top = groups.Take(TopAuthors).Select(g => (Name: g.Key, Skills: g.Count(i => i.Kind == "Skill"), Plugins: g.Count(i => i.Kind == "Plugin"), Other: false)).ToList();
        if (groups.Count > TopAuthors)
        {
            top.Add((T.Get("dashboard.author.other"), groups.Skip(TopAuthors).Sum(g => g.Count(i => i.Kind == "Skill")), groups.Skip(TopAuthors).Sum(g => g.Count(i => i.Kind == "Plugin")), true));
        }

        var max = top.Max(t => t.Skills + t.Plugins);
        // Skills or plugins, whichever is more, comes first in color 1, as in the title
        var pluginsFirst = PluginsFirst(x);
        string skillKey = ChartKey(pluginsFirst ? 2 : 1), pluginKey = ChartKey(pluginsFirst ? 1 : 2);
        var sp = new StackPanel { Spacing = Space.M };
        foreach (var (name, skills, plugins, other) in top)
        {
            sp.Children.Add(Bar(Txt(ItemNames.Author(name), TextSize.Badge, true).With(b => b.TextTrimming = TextTrimming.CharacterEllipsis), pluginsFirst ? [(plugins, pluginKey), (skills, skillKey)] : [(skills, skillKey), (plugins, pluginKey)], skills + plugins, max,
                other ? null : () => x.Browse(skills >= plugins ? "Skill" : "Plugin", null, $"author:\"{name}\""), T.Get("dashboard.author.tip", ("author", ItemNames.Author(name)), ("skills", skills), ("plugins", plugins))));
        }

        sp.Children.Add(new WrapPanel
        {
            Children = { DotText(pluginsFirst ? T.Get("kind.plugins") : T.Get("kind.skills"), ChartKey(1)).With(t => t.Margin = new Thickness(0, Space.XS, Space.XL, 0)), DotText(pluginsFirst ? T.Get("kind.skills") : T.Get("kind.plugins"), ChartKey(2)).With(t => t.Margin = new Thickness(0, Space.XS, Space.XL, 0)) }
        });
        return sp;
    }
}
