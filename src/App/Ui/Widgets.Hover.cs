// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;
using Avalonia.Media;

namespace AiStackprint.Ui;

internal static partial class W
{
    /// <summary>
    /// A clickable row or chip: under the pointer its background eases to <paramref name="over"/> (default <see cref="Subtle"/>) and back to
    /// <paramref name="rest"/> (default transparent) in <see cref="Duration.Faster"/>. Buttons get the same from Fluent.
    /// </summary>
    public static T Hover<T>(this T b, string? over = null, string? rest = null) where T : Border
    {
        b.Transitions = Motion.Hover();
        b.PointerEntered += (_, _) => b.Themed(Border.BackgroundProperty, over ?? Subtle);
        b.PointerExited += (_, _) =>
        {
            if (rest == null)
            {
                b.Background = Brushes.Transparent;
            }
            else
            {
                b.Themed(Border.BackgroundProperty, rest);
            }
        };
        return b;
    }

    /// <summary>The class of a button that keeps its fill under the pointer (<see cref="KeepFill"/>; its style is in <see cref="Theme"/>'s inputs).</summary>
    public const string KeepFillClass = "keepFill";

    /// <summary>
    /// A color swatch keeps its color and border under the pointer and when pressed (a hover fill would hide the color it shows); the hand cursor says it can be clicked.
    /// Only the swatch: the buttons in its pop-up keep the normal hover.
    /// </summary>
    public static Button KeepFill(this Button b)
    {
        b.Cursor = Hand;
        b.Classes.Add(KeepFillClass);
        return b;
    }
}
