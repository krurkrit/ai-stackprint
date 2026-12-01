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
    /// <summary>Usage › app: the limits card and the usage card, and a button back to the app page.</summary>
    private Control UsagePage(AppDefinition d)
    {
        var appPage = Btn("App page", () => x.Go("App:" + d.Id), false, "apps").With(b => b.VerticalAlignment = VerticalAlignment.Top);
        var head = new DockPanel();
        DockPanel.SetDock(appPage, Dock.Right);
        head.Children.Add(appPage);
        head.Children.Add(Row(AppLogo(d.Logo, d.Category, Sizes.LogoXL), H1("Usage", "Usage", d.Name)));
        var cards = new List<Control> { head };
        if (LimitsView.Has(d))
        {
            cards.Add(LimitsView.Card(x, d));
        }

        if (UsageCard.Supports(d))
        {
            cards.Add(new UsageCard(x, d, _usage).Build());
        }

        if (cards.Count == 1)
        {
            cards.Add(Txt("No usage for this app: it has no live limits and its logs hold no token counts.", TextSize.Small, false, Muted));
        }

        return Page([.. cards]);
    }
}
