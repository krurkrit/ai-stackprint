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
        var cost = g.Id == Providers.Local ? "free" : g.Cost is { } c ? UsageCard.Money(c) : g.Tokens > 0 ? "no price" : "no logs read";
        var apps = Table.Build([new Col("App", "2*", Min: 110), new Col("How it signs in", "3*"), new Col("Route", "3*")],
            [.. g.Apps.Select(a => new TableRow([Txt(a.AppName, TextSize.Body, true), Txt(a.Hows.Count > 0 ? string.Join(", ", a.Hows) : "—", TextSize.TableCell),
                Route(a.Route)]))], "");
        var max = Math.Max(1, g.Models.Max(m => m.Tokens));
        var color = Color(g.Id);
        var models = Table.Build([new Col("Model", "3*", Min: 140), new Col("Where seen", "4*"), new Col($"Tokens, {Days} days", "2*"), new Col("", "*", true)],
            [.. g.Models.Select(m => new TableRow([Mono(m.Name), Txt(string.Join(", ", m.Where.Select(ItemBrowser.Breakable)), TextSize.TableCell, false, Muted), Meter(m.Tokens, max, color),
                Txt(m.Tokens > 0 ? UsageCard.Fmt(m.Tokens) : "—", TextSize.TableCell).With(t => t.HorizontalAlignment = HorizontalAlignment.Right)]))], "");
        return Section("cloud", g.Name, new StackPanel { Spacing = Space.L, Children = { apps, models } },
            Row(Dot(color), Txt($"{Days} days · {cost}", TextSize.Description, false, Muted)));
    }

    public static Border NotMatched(IReadOnlyList<ProviderModel> models) =>
        Section("info", $"Not matched · {models.Count}", new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt("No provider in the model data for these names. Add one on Catalog to give it a provider and a price.", TextSize.Description, false, Muted),
                Table.Build([new Col("Model", "3*", Min: 140), new Col("Where seen", "5*")],
                    [.. models.Select(m => new TableRow([Mono(m.Name), Txt(string.Join(", ", m.Where.Select(ItemBrowser.Breakable)), TextSize.TableCell, false, Muted)]))], "")
            }
        });

    /// <summary>"direct" muted, a route as an outlined label, an unknown route as —.</summary>
    public static Control Route(string? route) =>
        route == null ? Txt("—", TextSize.Description, false, Muted).With(t => ToolTip.SetTip(t, "Where this app sends requests is not known to AI Stackprint."))
        : route == RouteScan.Direct ? Txt(route, TextSize.Description, false, Muted)
        : TagUi.Labels([route])!;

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
