// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

// Design tokens: the only place sizes, spacing, radii and type sizes are written as numbers (docs/design-system.md).
// Views use these names, never literals; a test fails on a literal in a view. Colors are in Theme.
// Type sizes are for a 14 px base; W.Txt/W.Title/W.Size scale them with Settings › Appearance.
// The scales follow Fluent UI 2 (spacing ramp, corner radii, type ramp, icon sizes, control heights); docs/design-system.md lists them side by side.

/// <summary>
/// Type scale (px at the 14 px base). The six steps Settings › Appearance can size (<see cref="Services.TextSteps"/>) are set by <see cref="Apply"/> when the
/// appearance is applied, as the size they have at a 14 px Body, so <see cref="W.Size"/> scales them with Body as before; with no setting they are Fluent's.
/// </summary>
internal static class TextSize
{
    internal static double Tiny { get; private set; } = 10;      // dense labels: axis ticks, badges (Fluent: caption 2)
    internal static double Caption => Small;                     // captions, chips, hints (Fluent: caption 1)
    internal static double Small { get; private set; } = 12;     // secondary text, table cells, legends (Fluent has no 13: secondary text is caption 1)
    internal const double Body = 14;                             // default (Fluent: body 1)
    internal static double Subtitle { get; private set; } = 16;  // card titles (Fluent: subtitle 2)
    internal static double Title { get; private set; } = 20;     // section titles inside a page (Fluent: subtitle 1)
    internal static double Page { get; private set; } = 24;      // page titles (H1) (Fluent: title 3)
    internal static double Display { get; private set; } = 32;   // big numbers on cards (Fluent: title 1)

    /// <summary>Sets the six steps from the settings: each one's size in px for a Body of <paramref name="body"/> px, as its size at a 14 px Body.</summary>
    internal static void Apply(IReadOnlyDictionary<string, Models.TextSizeRule> rules, double body)
    {
        double Of(string key) => Services.TextSteps.Resolve(key, rules, body) * Services.TextSteps.BaseBody / body;
        Tiny = Of(Services.TextSteps.Tiny);
        Small = Of(Services.TextSteps.Small);
        Subtitle = Of(Services.TextSteps.Subtitle);
        Title = Of(Services.TextSteps.Title);
        Page = Of(Services.TextSteps.Page);
        Display = Of(Services.TextSteps.Display);
    }

    /// <summary>
    /// Fluent UI 2's line height for a type size (px at the 14 px base): 10/14, 12/16, 14/20, 16/22, 20/28, 24/32, 28/36, 32/40, 40/52.
    /// A size between two steps takes the lower step's height plus the same share of the gap (13 px: 18).
    /// </summary>
    internal static double Line(double size)
    {
        (double Size, double Line)[] ramp = [(10, 14), (12, 16), (14, 20), (16, 22), (20, 28), (24, 32), (28, 36), (32, 40), (40, 52), (68, 92)];
        if (size <= ramp[0].Size)
        {
            return Math.Round(size * 1.4);
        }

        for (var i = 1; i < ramp.Length; i++)
        {
            if (size <= ramp[i].Size)
            {
                var (s0, l0) = ramp[i - 1];
                var (s1, l1) = ramp[i];
                return Math.Round(l0 + (l1 - l0) * (size - s0) / (s1 - s0));
            }
        }

        return Math.Round(size * 1.35);
    }
}
