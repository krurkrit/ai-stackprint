// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>Color overrides for one theme as hex (#RRGGBB or #AARRGGBB); null = the app default.</summary>
public class ThemeColors
{
    /// <summary>Cards, lists, panels and text boxes (the main surface).</summary>
    public string? Card { get; set; }
    /// <summary>The page behind the cards.</summary>
    public string? Main { get; set; }
    /// <summary>The side menu.</summary>
    public string? Side { get; set; }
    /// <summary>The top bar.</summary>
    public string? Top { get; set; }
    public string? Text { get; set; }
    public string? Muted { get; set; }
    /// <summary>Dividers and input borders.</summary>
    public string? Border { get; set; }
    /// <summary>Links; empty: from the accent (or the theme's own when the accent is the default).</summary>
    public string? Link { get; set; }
    public string? Accent { get; set; }
    public string? Hover { get; set; }
    public string? Selection { get; set; }
    /// <summary>The chart palette, slot 1 first, as #RRGGBB; null or empty: the built-in eight. Past these, <see cref="Settings.ChartColors"/> decides.</summary>
    public List<string>? Chart { get; set; }
}
