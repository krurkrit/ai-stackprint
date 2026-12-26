// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class DashboardView
{
    /// <summary>
    /// "Apps": which app has how many plugins, skills, commands, agents and servers (<see cref="AppToolkit"/> drawn by <see cref="FlowChart"/>).
    /// A card as wide as the page, the levels line at its top right. Null when there is nothing to show.
    /// </summary>
    internal static Control? AppToolkits(Ctx x)
    {
        var flow = AppToolkit.From(x.S.Items, x.S.Mcp, x.S.Apps);
        if (flow.Empty)
        {
            return null;
        }

        // The right column of the chart is the levels; a line says so, with the ⓘ that explains them, so "User" is not read as a person
        var levels = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Children =
            {
                Txt(T.Get("column.level"), TextSize.Description).With(t => t.VerticalAlignment = VerticalAlignment.Center),
                Levels.InfoButton().With(i =>
                {
                    i.Padding = new Avalonia.Thickness(Space.XXS, 0, 0, 0);   // as snug as the text around it, nothing before the colon: "Level ⓘ: User"
                    i.MinWidth = 0;
                    i.MinHeight = 0;
                    i.VerticalAlignment = VerticalAlignment.Center;
                }),
                Txt(": " + string.Join(", ", flow.Levels.Select(l => Levels.Name(l.Name))), TextSize.Description).With(t => t.VerticalAlignment = VerticalAlignment.Center),
            }
        };
        var chart = new FlowChart(flow, r => Open(x, flow, r), p => Open(x, p.Kind, p.Level), k => Open(x, k, null));
        chart.Enter("toolkit:" + string.Join(",", flow.Ribbons.Select(r => $"{r.AppIndex}{r.Kind}{r.Count}")));   // sweeps in app by app, the numbers count up
        return Section("apps", T.Get("kind.apps"), chart, levels);   // no kind legend: every kind is labelled on the chart
    }

    /// <summary>A kind opens its list, a kind-to-level ribbon the list at that <paramref name="level"/>; servers open the Servers page.</summary>
    internal static void Open(Ctx x, string kind, string? level)
    {
        if (kind == "Server")
        {
            x.Go("Mcp");
        }
        else if (level != null)
        {
            x.BrowseLevel(kind, level);
        }
        else
        {
            x.Browse(kind, null, null);
        }
    }

    /// <summary>A ribbon opens the list of its kind for its app; the "Others" ribbons and the servers open the whole list.</summary>
    internal static void Open(Ctx x, AppToolkit flow, ToolkitRibbon r)
    {
        if (r.Kind == "Server")
        {
            x.Go("Mcp");
            return;
        }

        x.Browse(r.Kind, flow.Apps[r.AppIndex].Id, null);
    }
}
