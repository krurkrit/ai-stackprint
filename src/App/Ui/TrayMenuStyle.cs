// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Styling;

namespace AiStackprint.Ui;

/// <summary>
/// A tighter tray menu. On Windows Avalonia draws the tray menu itself (a menu pop-up in its own window), so its rows follow our Fluent theme and
/// look larger than the system menus of other tray apps. Only a menu directly inside a window is styled: the app's own context menus open in
/// pop-ups and keep the normal size.
/// </summary>
internal static class TrayMenuStyle
{
    internal static Style Build() => new(x => x.OfType<Window>().Descendant().OfType<MenuFlyoutPresenter>().Descendant().OfType<MenuItem>())
    {
        Setters =
        {
            new Setter(Layoutable.MinHeightProperty, Sizes.TrayRow),
            new Setter(TemplatedControl.PaddingProperty, new Avalonia.Thickness(Space.M, Space.XXS)),
            new Setter(TemplatedControl.FontSizeProperty, W.Size(TextSize.Description)),
            new Setter(TemplatedControl.FontWeightProperty, W.WeightOf(TextSize.Description)),
        }
    };
}
