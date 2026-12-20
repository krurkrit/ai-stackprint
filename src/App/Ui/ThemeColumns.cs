// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The Light and Dark theme columns of Appearance › Colors: each column is drawn in its own theme whichever theme the app is in (its card
/// color behind it, its text, inputs and pop-ups), so a color is seen on the card it is for and a changed card color shows at once.
/// </summary>
internal static class ThemeColumns
{
    /// <summary><paramref name="c"/> in the light or dark theme.</summary>
    public static Control Scope(bool dark, Control c) => new ThemeVariantScope { RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light, Child = c };

    /// <summary>
    /// A card behind grid columns 1 (light) and 2 (dark) over every row so far, under the cells, with a card's corners, border and padding
    /// (the cells move in from its edges: a card drawn past the grid would be cut off at the page's edge).
    /// </summary>
    public static void Backdrops(Grid g)
    {
        var last = Math.Max(g.RowDefinitions.Count - 1, 0);
        static bool InCard(Control c) => Grid.GetColumn(c) is 1 or 2;   // a column past them (the preview) sits beside the cards
        foreach (var cell in g.Children.Where(c => Grid.GetRow(c) == 0 || Grid.GetRow(c) + Grid.GetRowSpan(c) > last || InCard(c)))
        {
            var first = Grid.GetRow(cell) == 0;
            var end = Grid.GetRow(cell) + Grid.GetRowSpan(cell) > last;
            var side = InCard(cell) ? Space.XXL : 0;   // a label beside the cards keeps its place; only top and bottom match its row's cells
            cell.Margin = new Thickness(side, first ? Space.XXL : 0, side, end ? Space.XXL : 0);
        }

        for (var t = 0; t < 2; t++)
        {
            var card = Scope(t == 1, new Border { CornerRadius = new CornerRadius(Radius.Card), BorderThickness = new Thickness(Stroke.Thin) }
                .Themed(Border.BackgroundProperty, Surface).Themed(Border.BorderBrushProperty, BorderKey));
            card.ZIndex = -1;
            Grid.SetColumn(card, t + 1);
            Grid.SetRowSpan(card, Math.Max(g.RowDefinitions.Count, 1));
            g.Children.Insert(0, card);
        }
    }
}
