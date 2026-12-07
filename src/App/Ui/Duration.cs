// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

// Design tokens: the only place sizes, spacing, radii and type sizes are written as numbers (docs/design-system.md).
// Views use these names, never literals; a test fails on a literal in a view. Colors are in Theme.
// Type sizes are for a 14 px base; W.Txt/W.Title/W.Size scale them with Settings › Appearance.
// The scales follow Fluent UI 2 (spacing ramp, corner radii, type ramp, icon sizes, control heights); docs/design-system.md lists them side by side.

/// <summary>How long a motion takes, in milliseconds (the Fluent UI 2 durations). Enter with an ease-out, leave with an ease-in, move with an ease in-out (<see cref="Motion"/>).</summary>
internal static class Duration
{
    internal const int Faster = 100;   // hover, press; a pop-up closing
    internal const int Fast = 150;     // pop-ups, menus and drop-downs opening; the command palette; a dialog or toast closing
    internal const int Normal = 200;   // dialogs, toasts and the detail panel opening
    internal const int Gentle = 250;   // larger moves
    internal const int Slow = 400;     // charts growing
    internal const int Reveal = 1890;  // a chart whose parts draw in one after another (the Apps chart: 630 into the kinds, then 1,260 to the levels)
}
