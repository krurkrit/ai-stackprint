// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>The 16 colors of terminal output in logs (the numbers 0 to 15 of an ANSI color code), in sets a user can pick per theme (Appearance › Colors).</summary>
internal static class AnsiPalettes
{
    internal sealed record Choice(string Id, string[] Light, string[] Dark)
    {
        public string Label => Id switch
        {
            "soft" => T.Get("colors.terminal.soft"),
            "highContrast" => T.Get("colors.terminal.highContrast"),
            _ => T.Get("colors.terminal.standard")
        };
    }

    internal static readonly IReadOnlyList<Choice> All =
    [
        new("standard",
            ["#24292F", "#CF222E", "#116329", "#7D4E00", "#0550AE", "#8250DF", "#1B7C83", "#6E7781", "#57606A", "#A40E26", "#1A7F37", "#633C01", "#0969DA", "#6639BA", "#3192AA", "#8C959F"],
            ["#6E7681", "#F47067", "#57AB5A", "#C69026", "#539BF5", "#B083F0", "#39C5CF", "#ADBAC7", "#909DAB", "#FF938A", "#6BC46D", "#DAAA3F", "#6CB6FF", "#DCBDFB", "#56D4DD", "#CDD9E5"]),
        new("soft",
            ["#3B4048", "#B5535B", "#4F7F5A", "#9A7A2E", "#4A78A8", "#8566B5", "#3F8A91", "#7A8088", "#5E656E", "#C97078", "#68996F", "#B3913F", "#6190C0", "#9D82C9", "#5BA0A6", "#9AA0A8"],
            ["#7C8590", "#E08A84", "#7DB383", "#D0AB5A", "#7FA8E0", "#BE9DE8", "#6BC0C8", "#B8C0CA", "#98A2AE", "#F0A8A2", "#95C89A", "#E0C070", "#9BBDEB", "#D2BAF0", "#8AD0D6", "#D6DDE6"]),
        new("highContrast",
            ["#000000", "#A1000F", "#005A12", "#6A3E00", "#003E9B", "#5B1FB8", "#00606B", "#3A3A3A", "#1F1F1F", "#C40019", "#00770F", "#834D00", "#0052C2", "#6F2CD4", "#007985", "#555555"],
            ["#9AA4B0", "#FF7B72", "#56D364", "#E3B341", "#79C0FF", "#D2A8FF", "#56D4DD", "#E6EDF3", "#C0C8D2", "#FFA198", "#7EE787", "#F2CC60", "#A5D6FF", "#E2C5FF", "#76E3EA", "#FFFFFF"]),
    ];

    /// <summary>The ids in use for the light and dark theme; set by <see cref="Theme.Appearance"/>.</summary>
    internal static string LightId { get; set; } = All[0].Id;
    internal static string DarkId { get; set; } = All[0].Id;

    internal static Choice Find(string? id) => All.FirstOrDefault(c => c.Id == id) ?? All[0];

    /// <summary>The color of ANSI number <paramref name="index"/> (0 to 15) in a theme.</summary>
    internal static Color Color(int index, bool dark)
    {
        var set = Find(dark ? DarkId : LightId);
        return Avalonia.Media.Color.Parse((dark ? set.Dark : set.Light)[Math.Clamp(index, 0, 15)]);
    }
}
