// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>An app's Provider card: the providers of the models it names or used, and the route (Models › Providers, for this app only).</summary>
internal partial class AppDetailView
{
    private Control Provider(AppDefinition d)
    {
        var host = new ContentControl();
        var ctx = x;
        Busy.Into(host, "Reading its logs…", ct => ProviderCards.Read(ctx, [d], ct), ProviderRows);
        var all = Btn("Every app", x.ShowProviders, false, "cloud").With(b => ToolTip.SetTip(b, "Providers of every app, on the Models page"));
        return Section("cloud", "Provider", new StackPanel { Spacing = Space.L, Children = { host, RoutesByProvider(d) } }, all);
    }

    /// <summary>An app that keeps a base URL for each provider in its config (OpenCode) lists them; nothing for the others.</summary>
    private Control RoutesByProvider(AppDefinition d)
    {
        var each = x.Routes().PerProvider(d);
        if (each.Count == 0)
        {
            return new Control();
        }

        return new StackPanel
        {
            Spacing = Space.S,
            Children =
            {
                Txt("Routes by provider, from its config", TextSize.Description, false, Muted),
                Table.Build([new Col("Provider", "2*", Min: 110), new Col("Route", "7*")],
                    [.. each.Select(p => new TableRow([Mono(p.Id), ProviderCards.Route(p.Route.Label)]))], "")
            }
        };
    }

    private static Control ProviderRows(ProviderMap map)
    {
        if (map.Groups.Count == 0 && map.NotMatched.Count == 0)
        {
            return Txt($"No model names found in its config files or the last {ProviderCards.Days} days of logs.", TextSize.Description, false, Muted);
        }

        var rows = map.Groups.Select(g => new TableRow([DotText(g.Name, ProviderCards.Color(g.Id)), Txt(string.Join(" · ", g.Models.Select(m => m.Name)), TextSize.TableCell),
            ProviderCards.Route(g.Apps.FirstOrDefault()?.Route)])).ToList();
        rows.AddRange(map.NotMatched.Select(m => new TableRow([Txt("Not matched", TextSize.TableCell, false, Muted), Txt(m.Name, TextSize.TableCell), new Control()])));
        return Table.Build([new Col("Provider", "2*", Min: 110), new Col("Models", "4*"), new Col("Route", "3*")], rows, "");
    }
}
