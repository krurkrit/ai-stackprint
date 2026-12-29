// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The Projects column: each folder's share of the week's tokens. The folders come from the logs, so it needs no project in the list; one that is not there
/// opens the Projects page, and with an empty list so does a link that says so.
/// </summary>
internal sealed partial class WeekCard
{
    private StackPanel Projects(WeekReport week)
    {
        var (now, before) = (week.Now, week.Before);
        var unit = T.Get("week.workedOn");
        if (now.Projects.Count == 0)
        {
            return now.Tokens == 0 ? Figure("0", unit, null, Note("week.projects.none")) : Figure("–", "", null, Note("week.projects.notSaid"));
        }

        var rows = new StackPanel { Spacing = Space.M };
        foreach (var (name, tokens) in now.Projects.Take(MostRows))
        {
            var share = (double)tokens / now.Tokens;
            var added = _x.S.Projects.Where(p => Ctx.ProjectName(p).Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
            var tip = added.Count == 1 ? added[0] : T.Get(added.Count == 0 ? "week.projects.notAdded" : "week.projects.several", ("project", name));
            var bar = new Grid { Height = Sizes.BarWidget, ColumnDefinitions = [new(share, GridUnitType.Star), new(Math.Max(0, 1 - share), GridUnitType.Star)] };
            bar.Children.Add(new Border { CornerRadius = new CornerRadius(Radius.Pill) }.Themed(Border.BackgroundProperty, Subtle).With(b => Grid.SetColumnSpan(b, 2)));
            bar.Children.Add(new Border { CornerRadius = new CornerRadius(Radius.Pill) }.Themed(Border.BackgroundProperty, ChartKey(1)));
            rows.Children.Add(new StackPanel
            {
                Spacing = Space.XXS,
                Children = { Line(null, Link(name, () => _x.Go(added.Count == 1 ? "Project:" + added[0] : "Projects"), tip: tip), share.ToString("P0")), bar }
            });
        }

        More(rows, now.Projects.Count, MostRows);
        if (_x.S.Projects.Count == 0)
        {
            rows.Children.Add(Link(T.Get("week.projects.add"), () => _x.Go("Projects"), Accent, T.Get("week.projects.add.tip")));
        }

        return Figure(now.Projects.Count.ToString("N0"), unit, before == null ? null : Difference(now.Projects.Count - before.Projects.Count), rows);
    }
}
