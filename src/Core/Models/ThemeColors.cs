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
    /// <summary>Status text (7.1:1 on the card): "Installed", warnings, errors.</summary>
    public string? SuccessText { get; set; }
    public string? WarningText { get; set; }
    public string? ErrorText { get; set; }
    /// <summary>Status marks (icons, dots, bars; 3:1 on the card).</summary>
    public string? SuccessMark { get; set; }
    public string? WarningMark { get; set; }
    public string? ErrorMark { get; set; }
    /// <summary>The fill of Remove, Delete and Clear buttons; hover and pressed are made from it.</summary>
    public string? Danger { get; set; }
    /// <summary>New log lines, steps and search results while they fade: the fill, and the ring around it.</summary>
    public string? NewLine { get; set; }
    public string? NewLineRing { get; set; }
    /// <summary>Changed, added and removed lines in a diff.</summary>
    public string? Changed { get; set; }
    public string? Added { get; set; }
    public string? Removed { get; set; }
    /// <summary>The syntax colors of code, logs and configs: the id of one of the app's code themes for this theme (null: Light+ or Dark+).</summary>
    public string? CodeTheme { get; set; }
    /// <summary>The colors of terminal output in logs: the id of one of the app's terminal palettes (null: Standard).</summary>
    public string? TerminalColors { get; set; }
    /// <summary>The chart palette, slot 1 first, as #RRGGBB; null or empty: the built-in eight. Past these, <see cref="Settings.ChartColors"/> decides.</summary>
    public List<string>? Chart { get; set; }

    /// <summary>Back to the app's colors, every one but the chart palette (which has its own reset).</summary>
    public void ClearColors()
    {
        (Card, Main, Side, Top, Text, Muted, Border, Link) = (null, null, null, null, null, null, null, null);
        (Accent, Hover, Selection) = (null, null, null);
        (SuccessText, WarningText, ErrorText, SuccessMark, WarningMark, ErrorMark, Danger) = (null, null, null, null, null, null, null);
        (NewLine, NewLineRing, Changed, Added, Removed) = (null, null, null, null, null);
        (CodeTheme, TerminalColors) = (null, null);
    }
}
