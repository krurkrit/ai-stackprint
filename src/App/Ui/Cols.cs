// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>
/// Columns that appear on several pages. Order on every page: the main value (name), then from the biggest scope to the smallest (App, Level, Type),
/// then details (Version, Runs, Path ...), then the buttons. A column of the same kind has the same width everywhere.
/// </summary>
internal static class Cols
{
    private static string Px(double v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);

    public static Col Name(string? head = null, string width = "2*") => new(head ?? T.Get("column.name"), width, Min: 120);
    public static Col App(string? head = null) => new(head ?? T.Get("column.app"), Px(Widths.ColApp));
    public static Col Level() => new(T.Get("column.level"), Px(Widths.ColLevel), Help: Levels.Help);
    public static Col Type(string? head = null, Func<Control>? help = null) => new(head ?? T.Get("column.type"), Px(Widths.ColType), Help: help);
    public static Col Status() => new(T.Get("column.status"), Px(Widths.ColStatus));
    public static Col Version() => new(T.Get("column.version"), Px(Widths.ColVersion));
    public static Col Count(string head) => new(head, Px(Widths.ColCount), true);
    public static Col Path() => new(T.Get("column.path"), "3*");
    public static Col Source() => new(T.Get("column.source"), "2*", Min: 120);
    public static Col Action() => new("", Px(Widths.ColAction), true);
    public static Col Actions() => new("", Px(Widths.ColActions), true);
    /// <summary>The buttons of a list where a row can also have an Update button.</summary>
    public static Col ActionsUpdate() => new("", Px(Widths.ColActionsUpdate), true);
    public static Col Button() => new("", Px(Widths.ColButton), true);
    /// <summary>Two buttons side by side.</summary>
    public static Col Buttons() => new("", Px(2 * Widths.ColButton), true);

    /// <summary>A column of a fixed width from <see cref="Widths"/> (History's When and Change).</summary>
    public static Col Fixed(string head, double width, bool right = false) => new(head, Px(width), right);

    /// <summary>Whether <paramref name="c"/> holds icon buttons: its cell is packed to the right edge with no gap, so the row's right padding equals its left.</summary>
    public static bool IsButtons(Col c) => c.Head == "" && (c.Width == Action().Width || c.Width == Actions().Width);
}
