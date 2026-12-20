// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

// Design tokens: the only place sizes, spacing, radii and type sizes are written as numbers (docs/design-system.md).
// Views use these names, never literals; a test fails on a literal in a view. Colors are in Theme.
// Type sizes are for a 14 px base; W.Txt/W.Title/W.Size scale them with Settings › Appearance.
// The scales follow Fluent UI 2 (spacing ramp, corner radii, type ramp, icon sizes, control heights); docs/design-system.md lists them side by side.

/// <summary>Sizes of shared pieces. Input height is measured from the font (<see cref="Theme.InputHeight"/>).</summary>
internal static class Sizes
{
    internal const double Dot = 8;           // legend and status dots
    internal const double GraphNodeY = 16;   // where the dot of a hidden step sits (a shown card: the middle of its first line)
    internal const double GraphNode = 4;     // radius of a step's dot in the sub-agent graph (your prompts and errors: one more)
    internal const double GraphBend = 14;    // how far above or below its dot a branch line turns toward the main line
    internal const double RadioDot = 8;      // the dot inside a selected radio button (the control default, 12, is large and bright in a 20 px ring)
    internal const double Bar = 10;          // bar charts and progress bars
    internal const double BarThin = 8;       // progress bars inside dense rows
    internal const double RibbonNode = 4;    // the node bars of the Apps ribbon chart
    internal const double BarWidget = 6;     // the usage widget's bars (round ends: radius half of this)
    internal const double WidgetButton = 24; // the widget's gear and close buttons
    internal const double PaceMark = 2;      // the even-pace mark across a widget bar
    internal const double PaceMarkRise = 3;  // how far the pace mark runs above and below the bar
    internal const double ScreenEdge = 10;   // the tray notice and alert pop-ups: from the edges of the work area
    internal const double NoticeIcon = 14;   // the app logo beside "AI Stackprint" on the notice and alerts
    internal const double Loader = 56;       // the big loading icon (DotsLoader) of a page that is still loading
    internal const double StarMin = 48;      // the least a star column counts for when a table works out its narrowest width
    internal const double IconTile = 32;     // tinted square behind a card or row icon
    internal const double TileGlyph = 0.625; // icon size as a share of its tile (20 in 32)
    internal const double LogoGlyph = 0.6;   // logo size as a share of its tile
    internal const double TileCorner = 0.25; // corner radius of an icon or logo tile as a share of its side
    internal const double LogoS = 24;        // app logo in dense rows and charts
    internal const double LogoM = 28;        // app logo in tables
    internal const double LogoL = 32;        // app logo in headers
    internal const double CompactControl = 24;   // pills, toolbar and inline buttons (Fluent: small control)
    internal const double LargeControl = 40;     // the command palette search box (Fluent: large control)
    internal const double NavItem = 36;          // side menu entries (Fluent: 36 with 2 px above and below, so a row every 40)
    internal const double NavIndicator = 16;     // the accent pill at the left of the selected side menu entry
    internal const double ScrollGutter = 12;     // room kept beside a list for its scroll bar, which lies over the content (Fluent's bar when the pointer is on it)
    internal const double LogoXL = 56;           // app or project logo beside a page title
    internal const double TrayRow = 24;          // a tray menu row (the system tray menus of other apps are about this tall)
    internal const double IconBox = 24;          // coordinate box icon paths are drawn in
    internal const double Swatch = 28;           // color swatch buttons
    internal const double Dimmed = 0.45;         // opacity of what steps back: settings under an off switch, the other parts of a bar
    internal const double ShadowRoom = 24;       // transparent room around a dialog card for its shadow
    internal const double Splitter = 6;          // drag handle between resizable panes
    internal const double LabelColumn = 170;     // name column of dashboard bars
    internal const double SyncName = 230;        // Agents sync: the item name column
    internal const double SyncCell = 44;         // Agents sync: one app's column
    internal static readonly Avalonia.CornerRadius SyncDotCorner = new(SyncDot / 2);
    internal static readonly Avalonia.Thickness SyncRing = new(Stroke.Medium);   // the ring of "none"
    internal const double SyncStatus = 190;      // Agents sync: what differs in a row
    internal const double SyncDot = 12;          // Agents sync: the dot of a cell
    internal const double DiffFiles = 150;       // side-by-side diff: the file list, before it scrolls
    internal static readonly Avalonia.Thickness DiffEdgeBefore = new(Stroke.Thin, 0, 0, 0);   // the line before the middle gutter
    internal static readonly Avalonia.Thickness DiffEdgeAfter = new(0, 0, Stroke.Thin, 0);   // the line after a line number column
    internal const double DiffStrip = 3;         // side-by-side diff: the thin line where the other side has no lines
    internal const double DiffNumber = 52;       // side-by-side diff: the line number column
    internal const double DiffGutter = 72;       // side-by-side diff: the middle column with the arrows
    internal const double DiffArrows = 40;       // side-by-side editors: the column beside each editor with the arrows that copy a change
    internal const double NumberColumn = 48;     // count column of dashboard bars
}
