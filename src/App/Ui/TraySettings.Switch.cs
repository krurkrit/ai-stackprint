// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class TraySettings
{
    /// <summary>Greys out <paramref name="c"/> and stops its input while what it depends on is off (<paramref name="on"/> false).</summary>
    public static void Dim(Control c, bool on)
    {
        c.IsEnabled = on;
        c.Opacity = on ? 1 : Sizes.Dimmed;   // labels are text blocks, which a disabled parent does not grey
    }

    /// <summary>
    /// A switch and then its label, and under the label what it does (<paramref name="note"/>), so the two read as one. The switch is on the left like every
    /// other switch in Settings (it was at the far right, away from its label on a wide page).
    /// </summary>
    public static Control Switch(string label, bool on, Action<bool> set, string? note = null)
    {
        var sw = new ToggleSwitch { IsChecked = on };
        sw.IsCheckedChanged += (_, _) => set(sw.IsChecked == true);
        return Labeled(sw, label, note);
    }

    /// <summary>
    /// The row of <see cref="Switch"/> for a switch the caller keeps (to read it or to dim what depends on it): the label beside the switch, never
    /// inside it, so every settings switch has its label the same gap from the switch.
    /// </summary>
    public static Control Labeled(ToggleSwitch sw, string label, string? note = null)
    {
        sw.OnContent = null;
        sw.OffContent = null;
        sw.MinWidth = 0;
        sw.VerticalAlignment = VerticalAlignment.Center;
        sw.Margin = new Thickness(0, 0, Space.M, 0);
        var d = new DockPanel();
        DockPanel.SetDock(sw, Dock.Left);
        d.Children.Add(sw);
        var text = new StackPanel { Spacing = Space.XXS, VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(Txt(label, TextSize.Body));
        if (note != null)
        {
            text.Children.Add(Txt(note, TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap));
        }

        d.Children.Add(text);
        return d;
    }
}
