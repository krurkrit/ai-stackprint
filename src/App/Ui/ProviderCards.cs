// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Models › Providers and an app's Provider card: a card per provider with its apps (how they sign in, the route) and the models seen.</summary>
internal static class ProviderCards
{
    public const int Days = 30;

    /// <summary>Reads the logs of the last <see cref="Days"/> days for <paramref name="defs"/> and groups what was found (on a worker thread).</summary>
    public static ProviderMap Read(Ctx x, IReadOnlyList<AppDefinition> defs, CancellationToken ct)
    {
        var usage = UsageReport.Compute(defs, [.. x.S.Projects], DateTime.Today.AddDays(1 - Days), ct, x.Archive);
        var keys = x.Keys();
        return Providers.Build(defs, usage, x.S.Items, keys.Rows, x.Routes(), ModelCatalog.Load(), PathUtil.Home);
    }

    /// <summary>The color of a provider, as on Models › Value (<see cref="Providers.Order"/>).</summary>
    public static string Color(string provider) => ChartKey(Providers.Order(ModelCatalog.Load()).IndexOf(provider) + 1);

    public static Border Card(ProviderGroup g)
    {
        var cost = g.Id == Providers.Local ? T.Get("provider.cost.free") : g.Cost is { } c ? UsageCard.Money(c) : g.Tokens > 0 ? T.Get("provider.cost.none") : T.Get("provider.cost.noLogs");
        var apps = Table.Build([new Col(T.Get("column.app"), "2*", Min: 110), new Col(T.Get("keys.column.how"), "3*"), new Col(T.Get("provider.route"), "3*")],
            [.. g.Apps.Select(a => new TableRow([Txt(a.AppName, TextSize.Body, true), Txt(a.Hows.Count > 0 ? string.Join(", ", a.Hows) : "—", TextSize.TableCell),
                Route(a.Route)]))], "");
        var max = Math.Max(1, g.Models.Max(m => m.Tokens));
        var color = Color(g.Id);
        var models = Table.Build([new Col(T.Get("provider.model"), "3*", Min: 140), new Col(T.Get("provider.whereSeen"), "4*"), new Col(T.Get("provider.tokens", ("count", Days)), "2*"), new Col("", "*", true)],
            [.. g.Models.Select(m => new TableRow([Mono(m.Name), Txt(string.Join(", ", m.Where.Select(ItemBrowser.Breakable)), TextSize.TableCell, false, Muted), Meter(m.Tokens, max, color),
                Txt(m.Tokens > 0 ? UsageCard.Fmt(m.Tokens) : "—", TextSize.TableCell).With(t => t.HorizontalAlignment = HorizontalAlignment.Right)]))], "");
        return Section("cloud", T.Get(g.Name), new StackPanel { Spacing = Space.L, Children = { apps, models } },
            Row(Dot(color), Txt(T.Get("provider.period", ("period", T.Get("common.days", ("count", Days))), ("cost", cost)), TextSize.Description, false, Muted)));
    }

    public static Border NotMatched(IReadOnlyList<ProviderModel> models) =>
        Section("info", T.Get("provider.notMatched.title", ("count", models.Count)), new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt(T.Get("provider.notMatched.text"), TextSize.Description, false, Muted),
                Table.Build([new Col(T.Get("provider.model"), "3*", Min: 140), new Col(T.Get("provider.whereSeen"), "5*")],
                    [.. models.Select(m => new TableRow([Mono(m.Name), Txt(string.Join(", ", m.Where.Select(ItemBrowser.Breakable)), TextSize.TableCell, false, Muted)]))], "")
            }
        });

    /// <summary>"direct" muted, a route as an outlined label, an unknown route as —.</summary>
    public static Control Route(Phrase? route) =>
        route == null ? Txt("—", TextSize.Description, false, Muted).With(t => ToolTip.SetTip(t, T.Get("provider.route.unknown")))
        : RouteScan.Direct.Equals(route) ? Txt(T.Get(route), TextSize.Description, false, Muted)
        : TagUi.Labels([T.Get(route)])!;

    private static Control Meter(long n, long max, string color)
    {
        if (n <= 0)
        {
            return new Control();
        }

        var bar = new Grid { Height = Sizes.Bar, VerticalAlignment = VerticalAlignment.Center, ColumnDefinitions = new ColumnDefinitions($"{n}*,{max - n}*") };
        bar.Children.Add(new Border { CornerRadius = new Avalonia.CornerRadius(Radius.Pill) }.Themed(Border.BackgroundProperty, color));
        return bar;
    }
}
