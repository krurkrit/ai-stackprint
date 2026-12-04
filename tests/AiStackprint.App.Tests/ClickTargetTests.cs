// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Fluent UI 2 click targets: buttons show the hand like clickable rows, and a clickable row is reached and clicked with the keyboard.</summary>
public sealed class ClickTargetTests
{
    [AvaloniaFact]
    public void Buttons_toggles_and_drop_downs_show_the_hand_and_a_disabled_one_the_arrow()
    {
        var on = new Button { Content = "On" };
        var off = new Button { Content = "Off", IsEnabled = false };
        var check = new CheckBox { Content = "Check" };
        var combo = new ComboBox();
        Ui.Show(new StackPanel { Children = { on, off, check, combo } });

        Assert.Equal(W.Hand, on.Cursor);
        Assert.Equal(W.Hand, check.Cursor);
        Assert.Equal(W.Hand, combo.Cursor);
        Assert.NotEqual(W.Hand, off.Cursor);
    }

    [AvaloniaFact]
    public void A_clickable_table_row_is_a_tab_stop_that_Enter_and_Space_click()
    {
        var clicks = 0;
        var w = Ui.Show(Table.Build([new Col("Name", "*")], [new TableRow([W.Txt("Row")], () => clicks++)]));
        var row = w.GetVisualDescendants().OfType<Border>().First(b => b.Focusable);

        row.Focus(NavigationMethod.Tab);
        w.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        w.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");

        Assert.Equal(2, clicks);
        Assert.NotNull(row.FocusAdorner);
    }
}
