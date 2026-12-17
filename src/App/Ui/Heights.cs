// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

// Design tokens: the only place sizes, spacing, radii and type sizes are written as numbers (docs/design-system.md).
// Views use these names, never literals; a test fails on a literal in a view. Colors are in Theme.
// Type sizes are for a 14 px base; W.Txt/W.Title/W.Size scale them with Settings › Appearance.
// The scales follow Fluent UI 2 (spacing ramp, corner radii, type ramp, icon sizes, control heights); docs/design-system.md lists them side by side.

/// <summary>Heights of scrolling viewers (code, text, lists).</summary>
internal static class Heights
{
    internal const double LogRow = 30;       // one line of a conversation (and where the graph's dot sits)
    internal const double LogCardEstimate = 90;   // a conversation card not built yet: only for the scrollbar
    internal const double Chart = 240;       // a line chart inside a card (the limit pace chart)
    internal const double List = 260;        // a short list inside a card
    internal const double ViewerS = 320;     // command output, small editors
    internal const double Viewer = 420;      // code and text viewers inside a card
    internal const double ViewerL = 520;     // the log viewer, the command palette, images
}
