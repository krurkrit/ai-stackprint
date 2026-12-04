// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class DashboardView
{
    /// <summary>
    /// "Your stack": which app has how many plugins, skills, commands, agents and servers (<see cref="StackFlow"/> drawn by <see cref="FlowChart"/>).
    /// Null when there is nothing to show, so the page has no empty card.
    /// </summary>
    internal static Control? YourStack(Ctx x)
    {
        var flow = StackFlow.From(x.S.Items, x.S.Mcp, x.S.Apps);
        if (flow.Empty)
        {
            return null;
        }

        var key = new WrapPanel();
        foreach (var k in flow.Kinds)
        {
            key.Children.Add(DotText(k.Name, FlowChart.KindKey(k.Id!)).With(t => t.Margin = new Avalonia.Thickness(0, 0, Space.XL, Space.S)));
        }

        var body = new StackPanel { Spacing = Space.M, Children = { key, Motion.Grow(new FlowChart(flow, r => Open(x, flow, r)), "stack:" + string.Join(",", flow.Ribbons.Select(r => $"{r.AppIndex}{r.Kind}{r.Count}"))) } };
        return Section("flow", "Your stack", body);
    }

    /// <summary>A ribbon opens the list of its kind for its app; the "Other apps" ribbons and the servers open the whole list.</summary>
    internal static void Open(Ctx x, StackFlow flow, StackRibbon r)
    {
        if (r.Kind == "Server")
        {
            x.Go("Mcp");
            return;
        }

        x.Browse(r.Kind, flow.Apps[r.AppIndex].Id, null);
    }
}
