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

/// <summary>Type scale (px at the 14 px base).</summary>
internal static class TextSize
{
    internal const double Tiny = 10;      // dense labels: axis ticks, badges (Fluent: caption 2)
    internal const double Caption = 12;   // captions, chips, hints (Fluent: caption 1)
    internal const double Small = 12;     // secondary text, table cells, legends (Fluent has no 13: secondary text is caption 1)
    internal const double Body = 14;      // default (Fluent: body 1)
    internal const double Subtitle = 16;  // card titles (Fluent: subtitle 2)
    internal const double Title = 20;     // section titles inside a page (Fluent: subtitle 1)
    internal const double Page = 24;      // page titles (H1) (Fluent: title 3)
    internal const double Display = 32;   // big numbers on cards (Fluent: title 1)
}

/// <summary>Icon glyph sizes.</summary>
internal static class IconSize
{
    internal const double XS = 12;  // beside caption text
    internal const double S = 16;   // inline with text, buttons, inputs
    internal const double M = 20;   // card headers (inside an icon tile)
    internal const double L = 20;   // navigation (Fluent icon sizes: 12, 16, 20, 24)
}

/// <summary>Line widths.</summary>
internal static class Stroke
{
    internal const double Thin = 1;     // borders, dividers
    internal const double Medium = 2;   // rings, chart lines, focus marks
    internal const double Indicator = 3;   // the selected side menu entry's pill (Fluent selection indicator)
    internal const double Outline = 1.5;   // the ring in the surface color around a dot of the sub-agent graph
}

/// <summary>Sizes of shared pieces. Input height is measured from the font (<see cref="Theme.InputHeight"/>).</summary>
internal static class Sizes
{
    internal const double Dot = 8;           // legend and status dots
    internal const double GraphNodeY = 16;   // where a card's dot sits: level with its first line
    internal const double GraphNode = 4;     // radius of a step's dot in the sub-agent graph (your prompts and errors: one more)
    internal const double RadioDot = 8;      // the dot inside a selected radio button (the control default, 12, is large and bright in a 20 px ring)
    internal const double Bar = 10;          // bar charts and progress bars
    internal const double BarThin = 8;       // progress bars inside dense rows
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
    internal const double PillCorner = CompactControl / 2;   // a pill button: fully round, the radius is half its height
    internal const double LargeControl = 40;     // the command palette search box (Fluent: large control)
    internal const double NavItem = 36;          // side menu entries (Fluent: 36 with 2 px above and below, so a row every 40)
    internal const double NavIndicator = 16;     // the accent pill at the left of the selected side menu entry
    internal const double ScrollGutter = 12;     // room kept beside a list for its scroll bar, which lies over the content (Fluent's bar when the pointer is on it)
    internal const double LogoXL = 56;           // app or project logo beside a page title
    internal const double IconBox = 24;          // coordinate box icon paths are drawn in
    internal const double Swatch = 28;           // color swatch buttons
    internal const double Dimmed = 0.45;         // opacity of settings that do nothing while the switch above them is off
    internal const double ShadowRoom = 24;       // transparent room around a dialog card for its shadow
    internal const double Splitter = 6;          // drag handle between resizable panes
    internal const double LabelColumn = 170;     // name column of dashboard bars
    internal const double NumberColumn = 48;     // count column of dashboard bars
}

/// <summary>Widths of dialogs and side panels.</summary>
internal static class Widths
{
    internal const double LogTime = 64;      // time column of a conversation line
    internal const double LogWho = 130;      // who column of a conversation line
    internal const double GraphLane = 22;    // one lane of the sub-agent graph
    internal const double DialogS = 380;
    internal const double DialogM = 520;
    internal const double DialogL = 640;
    internal const double DialogXL = 760;   // a diagram that must show whole (the hook events)
    internal const double FontParent = 128;  // font setting control: parent drop-down (with its chain icon)
    internal const double FontFamily = 156; // family drop-down
    internal const double FontWeight = 160;  // weight drop-down, "Normal (400)"
    internal const double Field = 220;       // a drop-down or text box in a settings row
    internal const double FieldM = 160;      // a drop-down in a filter row
    internal const double FieldS = 120;      // a number box
    internal const double Search = 280;      // the search in a filter tool bar: narrower, it takes its own row
    internal const double LogLevel = 52;     // level column of a text-log row (ERROR, WARN)
    internal const double LabelXS = 80;      // label column of a filter row
    internal const double LabelS = 100;      // label column of a key-value list
    internal const double Label = 160;       // label column of a settings form
    internal const double LabelL = 220;      // label column with an app logo and name
    internal const double SideList = 260;    // list beside a viewer (log files)
    internal const double SidePanel = 340;   // details beside a list
    internal const double Popup = 300;       // search results and small pop-ups
    internal const double Legend = 180;      // chart legend
    internal const double TitleSearch = 280; // the search box in the middle of the title bar
    internal const double Text = 460;        // longest line of a message
    internal const double ColApp = 150;      // table columns that hold the same kind of value are the same width on every page (see Cols)
    internal const double ColLevel = 64;     // "Project" (the longest level) and the header's ⓘ
    internal const double ColType = 120;
    internal const double ColVersion = 100;
    internal const double ColStatus = 92;    // "Installed" in its pill / "Not found"
    internal const double ColCount = 80;
    internal const double ColAction = 32;    // one icon button (16 icon + 2 × 8 padding), right-aligned: the row's right padding equals its left
    internal const double ColActions = 96;   // three icon buttons, no gap
    internal const double Widget = 300;      // the usage widget, its settings pop-up and the alert pop-up
    internal const double WidgetBar = 120;   // shortest bar of a widget row: the widget is as wide as its longest line, and the bars take the rest
    internal const double WidgetLabel = 52;  // window name column of a widget row ("5-hour")
    internal const double WidgetPercent = 34;   // percent column of a widget row
    internal const double WidgetField = 80;     // label column of the widget's Background and Text settings
    internal const double WidgetIndent = 60;    // the line under a widget row starts under the bar (label + gap)
    internal const double Notice = 258;      // the "Still running in the tray" notice
    internal const double SubOption = 22;    // indent of a check box under another (a window under its app)
}

/// <summary>Heights of scrolling viewers (code, text, lists).</summary>
internal static class Heights
{
    internal const double LogRow = 30;       // one line of a conversation (and where the graph's dot sits)
    internal const double Chart = 240;       // a line chart inside a card (the limit pace chart)
    internal const double List = 260;        // a short list inside a card
    internal const double ViewerS = 320;     // command output, small editors
    internal const double Viewer = 420;      // code and text viewers inside a card
    internal const double ViewerL = 520;     // the log viewer, the command palette, images
}

/// <summary>How long a motion takes, in milliseconds (the Fluent UI 2 durations). Enter with an ease-out, leave with an ease-in, move with an ease in-out (<see cref="Motion"/>).</summary>
internal static class Duration
{
    internal const int Faster = 100;   // hover, press; a pop-up closing
    internal const int Fast = 150;     // pop-ups, menus and drop-downs opening; the command palette; a dialog or toast closing
    internal const int Normal = 200;   // dialogs, toasts and the detail panel opening
    internal const int Gentle = 250;   // larger moves
    internal const int Slow = 400;     // charts growing
}
