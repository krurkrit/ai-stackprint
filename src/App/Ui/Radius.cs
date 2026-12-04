// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

// Design tokens: the only place sizes, spacing, radii and type sizes are written as numbers (docs/design-system.md).
// Views use these names, never literals; a test fails on a literal in a view. Colors are in Theme.
// Type sizes are for a 14 px base; W.Txt/W.Title/W.Size scale them with Settings › Appearance.
// The scales follow Fluent UI 2 (spacing ramp, corner radii, type ramp, icon sizes, control heights); docs/design-system.md lists them side by side.

/// <summary>Corner radii.</summary>
internal static class Radius
{
    internal const double XS = 2;      // chart columns (Fluent: small)
    internal const double S = 4;       // bars, small chips, code blocks (Fluent: medium)
    internal const double M = 4;       // buttons, list rows, inputs (Fluent: medium, the radius of every control)
    internal const double L = 8;       // dialogs, pop-ups (Fluent: xLarge)
    internal const double Tile = Sizes.IconTile * Sizes.TileCorner;   // the card-header icon tile (8)
    internal const double Card = 12;   // cards (Fluent: 2xLarge)
    internal const double XL = 12;     // overlays (command palette, toasts)
    internal const double Pill = 999;  // dots, pills, round buttons
}
