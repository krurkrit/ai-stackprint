// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class DashboardView
{
    /// <summary>
    /// "Apps": which app has how many plugins, skills, commands, agents and servers (<see cref="AppToolkit"/> drawn by <see cref="FlowChart"/>).
    /// Null when there is nothing to show, so the page has no empty card.
    /// </summary>
    internal static Control? AppToolkits(Ctx x)
    {
        var flow = AppToolkit.From(x.S.Items, x.S.Mcp, x.S.Apps);
        if (flow.Empty)
        {
            return null;
        }

        var key = flow.Kinds.Select(k => (Control)DotText(k.Name, FlowChart.KindKey(k.Id!))).ToArray();   // the legend, top right
        var chart = new FlowChart(flow, r => Open(x, flow, r)) { Margin = new Avalonia.Thickness(0, Space.XXL - Space.L, 0, 0) };   // as far below the header as it is above the card's edge
        chart.Enter("toolkit:" + string.Join(",", flow.Ribbons.Select(r => $"{r.AppIndex}{r.Kind}{r.Count}")));   // sweeps in app by app, the numbers count up
        return Section("apps", "Apps", chart, key);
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
