// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class Dialogs
{
    /// <summary>What changed in one release, grouped as its notes are (New, Fixed …), with a button for its page on GitHub.</summary>
    public static Task WhatsNew(Window owner, string version, ReleaseNotes notes, Action openPage)
    {
        Window? w = null;
        var list = new StackPanel { Spacing = Space.S };
        foreach (var g in notes.Groups)
        {
            list.Children.Add(Row(Txt(g.Title, TextSize.Body, true), Txt(g.Items.Count.ToString(), TextSize.Description, false, Muted)).With(r => r.Margin = new Thickness(0, Space.M, 0, 0)));
            foreach (var item in g.Items)
            {
                list.Children.Add(Txt("• " + item, TextSize.Body).With(t => t.TextWrapping = TextWrapping.Wrap));
            }
        }

        w = Shell(T.Get("whatsNew.title", ("version", version)), new ScrollViewer { MaxHeight = Heights.Viewer, Content = list },
            Btn(T.Get("whatsNew.openPage"), openPage, false, "open"),
            Btn(T.Get("common.close"), () => w!.Close(), true).With(b =>
            {
                b.IsDefault = true;
                b.IsCancel = true;
            }));
        return w.ShowDialog(owner);
    }
}
