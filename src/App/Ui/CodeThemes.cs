// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using TextMateSharp.Grammars;

namespace AiStackprint.Ui;

/// <summary>The syntax color sets Appearance › Colors offers for code, logs and configs (the TextMate themes the app ships), a list for each theme: a set made for light text on dark would not read on a light card.</summary>
internal static class CodeThemes
{
    internal sealed record Choice(string Id, string Label, ThemeName Name);

    internal static readonly IReadOnlyList<Choice> Light =
    [
        new("lightPlus", "Light+", ThemeName.LightPlus),
        new("visualStudioLight", "Visual Studio Light", ThemeName.VisualStudioLight),
        new("quietLight", "Quiet Light", ThemeName.QuietLight),
        new("solarizedLight", "Solarized Light", ThemeName.SolarizedLight),
        new("atomOneLight", "Atom One Light", ThemeName.AtomOneLight),
        new("highContrastLight", "High contrast light", ThemeName.HighContrastLight),
    ];

    internal static readonly IReadOnlyList<Choice> Dark =
    [
        new("darkPlus", "Dark+", ThemeName.DarkPlus),
        new("visualStudioDark", "Visual Studio Dark", ThemeName.VisualStudioDark),
        new("monokai", "Monokai", ThemeName.Monokai),
        new("dimmedMonokai", "Dimmed Monokai", ThemeName.DimmedMonokai),
        new("solarizedDark", "Solarized Dark", ThemeName.SolarizedDark),
        new("atomOneDark", "Atom One Dark", ThemeName.AtomOneDark),
        new("tomorrowNightBlue", "Tomorrow Night Blue", ThemeName.TomorrowNightBlue),
        new("kimbieDark", "Kimbie Dark", ThemeName.KimbieDark),
        new("highContrastDark", "High contrast dark", ThemeName.HighContrastDark),
    ];

    /// <summary>The ids in use for the light and dark theme; set by <see cref="Theme.Appearance"/>.</summary>
    internal static string LightId { get; set; } = Light[0].Id;
    internal static string DarkId { get; set; } = Dark[0].Id;

    /// <summary>The choice with this id in a theme's list; the first (Light+ or Dark+) when it is empty or not known.</summary>
    internal static Choice Find(bool dark, string? id) => (dark ? Dark : Light).FirstOrDefault(c => c.Id == id) ?? (dark ? Dark : Light)[0];

    /// <summary>The TextMate theme code views use in a theme.</summary>
    internal static ThemeName Current(bool dark) => Find(dark, dark ? DarkId : LightId).Name;
}
