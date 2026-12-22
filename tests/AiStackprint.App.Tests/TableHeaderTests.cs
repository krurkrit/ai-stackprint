// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>A column header has a tooltip only when its text is cut off.</summary>
public class TableHeaderTests
{
    [AvaloniaFact]
    public void Only_a_cut_off_header_repeats_itself_in_a_tooltip()
    {
        const string Long = "A very long column header";
        var window = Ui.Show(Table.Build([new Col("Name", "*"), new Col(Long, "40", Min: 40)], [new TableRow([W.Txt("a"), W.Txt("b")])]));
        TextBlock Head(string s) => window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == s);

        Assert.Null(ToolTip.GetTip(Head("Name")));
        Assert.Equal(Long, ToolTip.GetTip(Head(Long)));
        window.Close();
    }
}
