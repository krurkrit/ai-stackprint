// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class DashboardView
{
    /// <summary>
    /// "App toolkits": which app has how many plugins, skills, commands, agents and servers (<see cref="AppToolkit"/> drawn by <see cref="FlowChart"/>).
    /// Null when there is nothing to show, so the page has no empty card.
    /// </summary>
    internal static Control? AppToolkits(Ctx x)
    {
        if (AppToolkit.From(x.S.Items, x.S.Mcp, x.S.Apps).Empty)
        {
            return null;
        }

        var host = new StackPanel { Spacing = Space.M };
        var level = "";   // "" = all levels
        void Show()
        {
            var flow = AppToolkit.From(x.S.Items, x.S.Mcp, x.S.Apps, level == "" ? null : level);
            var key = new WrapPanel();
            foreach (var k in flow.Kinds)
            {
                key.Children.Add(DotText(k.Name, FlowChart.KindKey(k.Id!)).With(t => t.Margin = new Avalonia.Thickness(0, 0, Space.XL, Space.S)));
            }

            Control chart = flow.Empty
                ? Txt("Nothing at this level.", TextSize.Small, false, Muted)
                : Motion.Grow(new FlowChart(flow, r => Open(x, flow, r)), $"toolkit:{level}:" + string.Join(",", flow.Ribbons.Select(r => $"{r.AppIndex}{r.Kind}{r.Count}")));
            host.Children.Clear();
            host.Children.Add(Segmented([("All", ""), .. Levels.Order.Select(l => (l, l))], level, v =>
            {
                level = v;
                Show();
            }));
            host.Children.Add(key);
            host.Children.Add(chart);
        }

        Show();
        return Section("flow", "App toolkits", host);
    }

    /// <summary>A ribbon opens the list of its kind for its app; the "Other apps" ribbons and the servers open the whole list.</summary>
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
