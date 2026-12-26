// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Levels in priority order (highest first), their explanations, and the ⓘ pop-up that shows them.</summary>
internal static class Levels
{
    public static readonly string[] Order = ["System", "Local", "Project", "User"];

    public static int Rank(string level)
    {
        var i = Array.IndexOf(Order, level);
        return i < 0 ? Order.Length : i;
    }

    /// <summary>A level's name on screen. The value itself (<see cref="Order"/>) stays as it is in the scan, filters and settings.</summary>
    public static string Name(string level) => level switch
    {
        "System" => T.Get("level.system"),
        "Local" => T.Get("level.local"),
        "Project" => T.Get("level.project"),
        "User" => T.Get("level.user"),
        _ => level
    };

    /// <summary>The level, where it is, who it applies to and what it overrides.</summary>
    public static string Describe(string level) => level switch
    {
        "System" => T.Get("level.system.about"),
        "Local" => T.Get("level.local.about"),
        "Project" => T.Get("level.project.about"),
        "User" => T.Get("level.user.about"),
        _ => level
    };

    /// <summary>Small ⓘ button; click opens the levels explanation.</summary>
    public static Button InfoButton()
    {
        var b = IconBtn("info", T.Get("level.help.tip"), () => { });
        b.Flyout = InfoFlyout.Make(Help(), PlacementMode.BottomEdgeAlignedLeft);
        return b;
    }

    private static string Short(string level) => level switch
    {
        "System" => T.Get("level.system.short"),
        "Local" => T.Get("level.local.short"),
        "Project" => T.Get("level.project.short"),
        _ => T.Get("level.user.short")
    };

    /// <summary>The levels explanation (the content of the ⓘ pop-up, also on the Level column header): one line each.</summary>
    public static Control Help()
    {
        var list = HeaderHelp.Panel(T.Get("level.help.title"), Order.Select(l => (Name(l), Short(l))));
        list.Children.Insert(0, Txt(T.Get("level.help.order"), TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap));   // a note under the title
        return list;
    }
}
