// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The card of the widget's settings and the tray menu's Settings, drawn like the widget: its padding, corner and text sizes, a small title and
/// the widget's 24 px × (not a dialog's large title and padding), with the dialog shadow and room around it for that shadow.
/// </summary>
internal static class WidgetCard
{
    /// <summary>The width a body gets inside the card, so the card is as wide as the widget.</summary>
    public const double BodyWidth = Widths.Widget - 2 * (Space.L + Stroke.Thin);

    public static Border Make(string title, Action close, Control body)
    {
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, Space.S) };
        var x = UsageWidget.SmallBtn("dismiss", T.Get("common.close"), close);
        DockPanel.SetDock(x, Dock.Right);
        head.Children.Add(x);
        head.Children.Add(Txt(title, TextSize.Badge, true).With(t => t.VerticalAlignment = VerticalAlignment.Center));
        body.Width = BodyWidth;
        return new Border
        {
            Margin = new Thickness(Sizes.ShadowRoom),
            Padding = UsageWidget.CardPadding,
            CornerRadius = new CornerRadius(Radius.L),
            BorderThickness = new Thickness(Stroke.Thin),
            BoxShadow = Theme.DialogShadow(Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark),
            Child = new StackPanel { Children = { head, body } }
        }.Themed(Border.BackgroundProperty, Surface).Themed(Border.BorderBrushProperty, BorderKey);
    }
}
