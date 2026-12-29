// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

// Design tokens: the only place sizes, spacing, radii and type sizes are written as numbers (docs/design-system.md).
// Views use these names, never literals; a test fails on a literal in a view. Colors are in Theme.
// Type sizes are for a 14 px base; W.Txt/W.Title/W.Size scale them with Settings › Appearance.
// The scales follow Fluent UI 2 (spacing ramp, corner radii, type ramp, icon sizes, control heights); docs/design-system.md lists them side by side.

/// <summary>Widths of dialogs and side panels.</summary>
internal static class Widths
{
    internal const double LogTime = 64;      // time column of a conversation line
    internal const double LogWho = 130;      // who column of a conversation line
    internal const double GraphLane = 15;    // one lane of the sub-agent graph
    internal const double DialogS = 380;
    internal const double DialogM = 520;
    internal const double DialogL = 640;
    internal const double DialogXL = 760;   // a diagram that must show whole (the hook events)
    internal const double DialogXXL = 960;  // the rule editor: a condition inside a group still fits on one line
    internal const double FontParent = 160;  // font setting control: parent drop-down (with its chain icon); "Emphasis" and "Headings" fit
    internal const double FontFamily = 156; // family drop-down
    internal const double FontSize = 116;    // size: the number or its offset, whichever the mode shows, in the same width
    internal const double FontRow = 760;     // the longest font row: parent, family, size and weight with their mode buttons
    internal const double FontPreview = 170; // the sample beside a font row
    internal const double FontWeight = 160;  // weight: the drop-down ("Normal (400)") or the offset, in the same width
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
    internal const double Popup = 300;       // search results and small pop-ups
    internal const double Legend = 180;      // chart legend
    internal const double TitleSearch = 280; // the search box in the middle of the title bar
    internal const double Text = 460;        // longest line of a message
    internal const double WeekColumn = 150;  // Dashboard, Last 7 days: narrower, its columns go on two rows
    internal const double ColApp = 116;      // an app's name, no logo. Table columns that hold the same kind of value are the same width on every page (see Cols)
    internal const double ColChange = 150;   // a few words (History's Change) or a long head (Times run)
    internal const double ColLevel = 64;     // "Project" (the longest level) and the header's ⓘ
    internal const double ColType = 120;
    internal const double ColVersion = 100;
    internal const double ColStatus = 92;    // "Installed" in its pill / "Not found"
    internal const double ColCount = 80;
    internal const double ColAction = 32;    // one icon button (16 icon + 2 × 8 padding), right-aligned: the row's right padding equals its left
    internal const double ColActions = 96;   // three icon buttons, no gap
    internal const double ColActionsUpdate = 200;   // the same, with an Update button between them
    internal const double ColButton = 132;   // one text button ("Set to 90 days" on a Health row), right-aligned
    internal const double ColRestore = 150;  // "Restore…" and an icon button (History), right-aligned
    internal const double Widget = 300;      // the usage widget, its settings pop-up and the alert pop-up
    internal const double WidgetBar = 120;   // shortest bar of a widget row: the widget is as wide as its longest line, and the bars take the rest
    internal const double WidgetLabel = 52;  // window name column of a widget row ("5-hour")
    internal const double WidgetPercent = 34;   // percent column of a widget row
    internal const double WidgetField = 80;     // label column of the widget's Background and Text settings
    internal const double WidgetIndent = 60;    // the line under a widget row starts under the bar (label + gap)
    internal const double Notice = 258;      // the "Still running in the tray" notice
    internal const double RadioText = 28;    // where the text beside a radio button starts: a row without one is in line with it
    internal const double SubOption = 22;    // indent of a check box under another (a window under its app)
}
