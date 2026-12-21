// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The preview beside each row of Appearance › Colors: a small sample of what the color paints, drawn with the app's own keys, so it shows the colors as saved.</summary>
internal static partial class ColorSettings
{
    private static Border Frame(Control child, string? fill, string? border = BorderKey) => new Border
    {
        CornerRadius = new CornerRadius(Radius.M),
        BorderThickness = new Thickness(Stroke.Thin),
        Padding = new Thickness(Space.M, Space.XS),
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Center,
        Child = child
    }.With(b =>
    {
        if (fill != null)
        {
            b.Themed(Border.BackgroundProperty, fill);
        }

        if (border != null)
        {
            b.Themed(Border.BorderBrushProperty, border);
        }
    });

    private static Control Mono(string text, string? fill, string? ring = null) => Frame(Txt(text, TextSize.Description).With(t => t.FontFamily = Theme.Mono), fill, ring);

    private static Control Mark(string text, string textKey, string markKey) => Row(Dot(markKey), Txt(text, TextSize.Body, false, textKey));

    /// <summary>The sample for a row, by its kind (see <see cref="Default"/> for the kinds).</summary>
    private static Control Sample(int which) => which switch
    {
        Card => Frame(Txt("Skills in this project"), Surface),
        Card + 1 => Frame(Txt("Page background"), MainKey),
        Card + 2 => Frame(Txt("Dashboard · Apps"), SideKey),
        Card + 3 => Frame(Txt("AI Stackprint"), TopKey),
        TextColor => Txt("Skills that apply here"),
        TextColor + 1 => Txt("Last scanned 08:41", TextSize.Body, false, Muted),
        TextColor + 2 => new Border { Width = Widths.Label / 2, BorderThickness = new Thickness(0, Stroke.Thin, 0, 0), VerticalAlignment = VerticalAlignment.Center }.Themed(Border.BorderBrushProperty, BorderKey),
        TextColor + 3 => Txt("Open settings", TextSize.Body, false, Link),
        0 => Frame(Txt("Save changes", TextSize.Body, false, OnAccent), Accent, null),
        1 => Frame(Txt("Hovered row"), Subtle, null),
        2 => Frame(Txt("Selected row"), SelectionKey, null),
        Status => Mark("Installed", SuccessText, SuccessMark),
        Status + 1 => Mark("3 warnings", WarningKey, WarningMark),
        Status + 2 => Mark("Failed", ErrorKey, ErrorMark),
        Status + 3 => Mark("Installed", SuccessText, SuccessMark),
        Status + 4 => Mark("3 warnings", WarningKey, WarningMark),
        Status + 5 => Mark("Failed", ErrorKey, ErrorMark),
        Status + 6 => Frame(Txt("Remove", TextSize.Body, false, OnError), ErrorFill, null),
        Lines => Mono("08:41:07 new line", HighlightKey, HighlightRingKey),
        Lines + 1 => Mono("08:41:07 new line", HighlightKey, HighlightRingKey),
        Lines + 2 => Mono("name: review", DiffChanged, null),
        Lines + 3 => Mono("+ allow: Read", DiffAdded, null),
        _ => Mono("− allow: Bash", DiffRemoved, null)
    };
}
