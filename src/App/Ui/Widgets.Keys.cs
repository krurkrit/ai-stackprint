// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;

namespace AiStackprint.Ui;

internal static partial class W
{
    /// <summary>
    /// Fluent UI 2: a clickable row, card, chip or link is reached with Tab like a button: Enter or Space clicks it, and keyboard focus draws a ring around it
    /// (the ring shows only for the keyboard, not for a click). Call beside the control's pointer click, with the same action.
    /// </summary>
    public static T Keys<T>(this T c, Action click) where T : Control
    {
        c.Focusable = true;
        c.FocusAdorner = new FuncTemplate<Control>(() => new Border
        {
            BorderThickness = new Thickness(Stroke.Medium),
            CornerRadius = c is Border b && b.CornerRadius != default ? b.CornerRadius : new CornerRadius(Radius.M),
            Margin = new Thickness(-Stroke.Medium),
            IsHitTestVisible = false
        }.Themed(Border.BorderBrushProperty, Text));   // Fluent's focus stroke: the text color, black in light and white in dark
        c.KeyDown += (_, e) =>
        {
            if (e.Key is Key.Enter or Key.Space && ReferenceEquals(e.Source, c))
            {
                e.Handled = true;
                click();
            }
        };
        return c;
    }
}
