// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// A page's explanation under its title: one line, and the details behind an ⓘ right after it (a block of text above the list drew the eye before
/// what the page is for). The line keeps what matters for trust (what runs, what is read); the ⓘ has one short paragraph per topic.
/// </summary>
internal static class PageIntro
{
    /// <summary>The page title with the ⓘ right after it, for a page whose explanation needs no line of its own.</summary>
    public static Control Titled(string title, string about, params (string Head, string Body)[] details)
    {
        var help = IconBtn("info", about, () => { });
        help.Flyout = InfoFlyout.Make(HeaderHelp.Panel(about, details), PlacementMode.BottomEdgeAlignedLeft);
        help.VerticalAlignment = VerticalAlignment.Center;
        return Row(H1(title), help);
    }

    public static Control Build(string line, string title, params (string Head, string Body)[] details)
    {
        var help = IconBtn("info", title, () => { });
        help.Flyout = InfoFlyout.Make(HeaderHelp.Panel(title, details), PlacementMode.BottomEdgeAlignedLeft);
        help.VerticalAlignment = VerticalAlignment.Center;
        return Row(Txt(line, TextSize.Description, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center), help);
    }
}
