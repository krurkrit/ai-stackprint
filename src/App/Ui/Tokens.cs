// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

// Design tokens: the only place sizes, spacing, radii and type sizes are written as numbers (docs/design-system.md).
// Views use these names, never literals; a test fails on a literal in a view. Colors are in Theme.
// Type sizes are for a 14 px base; W.Txt/W.Title/W.Size scale them with Settings › Appearance.
// The scales follow Fluent UI 2 (spacing ramp, corner radii, type ramp, icon sizes, control heights); docs/design-system.md lists them side by side.

/// <summary>Spacing scale for gaps, margins and padding (the Fluent UI 2 ramp: 2, 4, 6, 8, 12, 16, 20, 24, 32; 8 is the default gap), and 1 for a hairline.</summary>
internal static class Space
{
    internal const double Hair = 1;    // between segments of a stacked bar
    internal const double XXS = 2;
    internal const double XS = 4;
    internal const double S = 6;
    internal const double M = 8;       // default gap between items in a row or list
    internal const double L = 12;      // between a label and its value; card header to body
    internal const double XL = 16;     // between cards
    internal const double XXL = 20;    // card padding; between page sections
    internal const double XXXL = 24;
    internal const double Page = 32;   // page side margins
}
