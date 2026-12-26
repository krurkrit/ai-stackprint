// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// An app's usage, kept apart from its inventory: <c>Usage:&lt;id&gt;</c> shows only Plan &amp; limits and the usage card;
/// the app page (<c>App:&lt;id&gt;</c>) shows none of it.
/// </summary>
internal partial class AppDetailView
{
    /// <summary>Usage › app (or one account of it): the limits card and the usage card, and a button back to the app page.</summary>
    private Control UsagePage(AppDefinition d)
    {
        var appPage = Btn(T.Get("app.page"), () => x.Go("App:" + d.Id), false, "apps").With(b => b.VerticalAlignment = VerticalAlignment.Top);
        var head = new DockPanel();
        DockPanel.SetDock(appPage, Dock.Right);
        head.Children.Add(appPage);
        head.Children.Add(Row(AppLogo(d.Logo, d.Category, Sizes.LogoXL), H1(T.Get("usage.title"), "Usage", d.Name)));
        var cards = new List<Control> { head };
        if (LimitsView.Has(d))
        {
            cards.Add(LimitsView.Card(x, d));
        }

        if (UsageCard.Supports(d))
        {
            cards.Add(LiveSessionsCard.Build(x, d));
            cards.Add(new UsageCard(x, d, _usage).Build());
        }
        else if (x.Limits?.History is { } history && LimitsView.Has(d))
        {
            cards.Add(Readings(d, history));
        }

        if (cards.Count == 1)
        {
            cards.Add(Txt(T.Get("app.noUsage"), TextSize.Description, false, Muted));
        }

        return Page([.. cards]);
    }

    private int _readingDays = 30;

    /// <summary>An app that keeps no token counts: its limit readings by day (<see cref="ReadingsCard"/>), over 90, 30 or 7 days; nothing until one is saved.</summary>
    private ContentControl Readings(AppDefinition d, Services.LimitHistory history)
    {
        var host = new ContentControl();
        var days = _readingDays;
        var today = DateOnly.FromDateTime(DateTime.Today);
        Busy.Into(host, T.Get("app.readings.reading"), _ => history.Daily(today.AddDays(1 - days), today).GetValueOrDefault(d.Id), r => r is { Days.Count: > 0 }
            ? ReadingsCard.Build(x, d, r, days, Segmented([(T.Get("common.days", ("count", 90)), "90"), (T.Get("common.days", ("count", 30)), "30"), (T.Get("common.days", ("count", 7)), "7")], days.ToString(System.Globalization.CultureInfo.InvariantCulture), v =>
            {
                _readingDays = int.Parse(v, System.Globalization.CultureInfo.InvariantCulture);
                x.Refresh();
            }))
            : new Panel());   // no reading in the period: the limits card above says what there is
        return host;
    }
}
