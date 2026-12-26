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
        Busy.Into(host, T.Get("app.provider.reading"), ct => ProviderCards.Read(ctx, [d], ct), ProviderRows);
        var all = Btn(T.Get("app.everyApp"), x.ShowProviders, false, "cloud").With(b => ToolTip.SetTip(b, T.Get("app.provider.every.tip")));
        return Section("cloud", T.Get("filter.provider"), new StackPanel { Spacing = Space.L, Children = { host, RoutesByProvider(d) } }, all);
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
                Txt(T.Get("app.provider.routes"), TextSize.Description, false, Muted),
                Table.Build([new Col(T.Get("filter.provider"), "2*", Min: 110), new Col(T.Get("provider.route"), "7*")],
                    [.. each.Select(p => new TableRow([Mono(p.Id), ProviderCards.Route(p.Route.Label)]))], "")
            }
        };
    }

    private static Control ProviderRows(ProviderMap map)
    {
        if (map.Groups.Count == 0 && map.NotMatched.Count == 0)
        {
            return Txt(T.Get("app.provider.none", ("days", ProviderCards.Days)), TextSize.Description, false, Muted);
        }

        var rows = map.Groups.Select(g => new TableRow([DotText(T.Get(g.Name), ProviderCards.Color(g.Id)), Txt(string.Join(" · ", g.Models.Select(m => m.Name)), TextSize.TableCell),
            ProviderCards.Route(g.Apps.FirstOrDefault()?.Route)])).ToList();
        rows.AddRange(map.NotMatched.Select(m => new TableRow([Txt(T.Get("provider.notMatched"), TextSize.TableCell, false, Muted), Txt(m.Name, TextSize.TableCell), new Control()])));
        return Table.Build([new Col(T.Get("filter.provider"), "2*", Min: 110), new Col(T.Get("provider.models"), "4*"), new Col(T.Get("provider.route"), "3*")], rows, "");
    }
}
