// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

// Design tokens: the only place sizes, spacing, radii and type sizes are written as numbers (docs/design-system.md).
// Views use these names, never literals; a test fails on a literal in a view. Colors are in Theme.
// Type sizes are for a 14 px base; W.Txt/W.Title/W.Size scale them with Settings › Appearance.
// The scales follow Fluent UI 2 (spacing ramp, corner radii, type ramp, icon sizes, control heights); docs/design-system.md lists them side by side.

/// <summary>Line widths.</summary>
internal static class Stroke
{
    internal const double Thin = 1;     // borders, dividers
    internal const double Medium = 2;   // rings, chart lines, focus marks
    internal const double Indicator = 3;   // the selected side menu entry's pill (Fluent selection indicator)
    internal const double Outline = 1.5;   // the ring in the surface color around a dot of the sub-agent graph
}
