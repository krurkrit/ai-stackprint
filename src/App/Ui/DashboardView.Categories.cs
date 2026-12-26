// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

using Avalonia.Controls;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class DashboardView
{
    /// <summary>
    /// What kinds of AI apps are installed (apps that are not installed do not count): a dot burst with the total in the middle, and the count of each.
    /// It fits one narrow column; the card opens the Apps page.
    /// </summary>
    private static Border Categories(List<AppInfo> apps, Action open)
    {
        var cats = apps.Where(a => a.Installed).GroupBy(a => a.Category).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).ToList();
        if (cats.Count == 0)
        {
            return Section("apps", T.Get("dashboard.categories"), Txt(T.Get("dashboard.noApps"), TextSize.Description, false, Muted)
                .With(t => t.TextWrapping = TextWrapping.Wrap));
        }

        var inst = cats.Sum(g => g.Count());
        var keys = RankKeys([.. cats.Select(g => (double)g.Count())]);   // largest first, in chart color 1, 2…, like the list reads
        var burst = new DotBurst([.. cats.Select((g, i) => (g.Count(), keys[i], AppCategories.One(g.Key) + ": " + g.Count()))], inst, T.Get("dashboard.categories.apps", ("count", inst)));
        var list = new StackPanel { Spacing = Space.M };
        foreach (var (g, i) in cats.Select((g, i) => (g, i)))
        {
            var n = g.Count();
            var row = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
                ColumnSpacing = Space.L,
                Background = Brushes.Transparent
            };
            row.PointerEntered += (_, _) => burst.Only(i);   // the list row points at its wedge
            row.PointerExited += (_, _) => burst.Only(null);
            row.Children.Add(Dot(keys[i]));
            row.Children.Add(Txt(AppCategories.One(g.Key), TextSize.Badge, true).With(t => Grid.SetColumn(t, 1)));
            row.Children.Add(Txt(n.ToString("N0"), TextSize.Description, false, Muted).With(t => Grid.SetColumn(t, 2)));
            list.Children.Add(row);
        }

        // The burst takes the middle of the room above the list, so the two fill the card however tall its row makes it
        Grid.SetRow(list, 1);
        var card = Section("apps", T.Get("dashboard.categories"), new Grid { RowDefinitions = new RowDefinitions("*,Auto"), RowSpacing = Space.L, Children = { burst.View, list } });
        card.Cursor = Hand;
        card.PointerReleased += (_, _) => open();
        card.Keys(open);
        return card;
    }
}
