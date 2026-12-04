// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

// Design tokens: the only place sizes, spacing, radii and type sizes are written as numbers (docs/design-system.md).
// Views use these names, never literals; a test fails on a literal in a view. Colors are in Theme.
// Type sizes are for a 14 px base; W.Txt/W.Title/W.Size scale them with Settings › Appearance.
// The scales follow Fluent UI 2 (spacing ramp, corner radii, type ramp, icon sizes, control heights); docs/design-system.md lists them side by side.

/// <summary>Icon glyph sizes.</summary>
internal static class IconSize
{
    internal const double XS = 12;  // beside caption text
    internal const double S = 16;   // inline with text, buttons, inputs
    internal const double M = 20;   // card headers (inside an icon tile)
    internal const double L = 20;   // navigation (Fluent icon sizes: 12, 16, 20, 24)
}
