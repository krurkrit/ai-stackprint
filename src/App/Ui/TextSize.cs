// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

// Design tokens: the only place sizes, spacing, radii and type sizes are written as numbers (docs/design-system.md).
// Views use these names, never literals; a test fails on a literal in a view. Colors are in Theme.
// Type sizes are for a 14 px base; W.Txt/W.Title/W.Size scale them with Settings › Appearance.
// The scales follow Fluent UI 2 (spacing ramp, corner radii, type ramp, icon sizes, control heights); docs/design-system.md lists them side by side.

/// <summary>
/// Type scale (px at the 14 px base). The steps below Body are set by <see cref="Apply"/> from the font settings (Settings › Appearance) when the appearance is
/// applied, as the size they have at a 14 px Body, so <see cref="W.Size"/> scales them with Body; with the default settings they are Fluent's.
/// </summary>
internal static class TextSize
{
    // Steps with a font setting of their own (px at the 14 px base; <see cref="Apply"/> sets them from Settings › Appearance)
    internal static TextStep Description { get; private set; } = new(12, Services.FontRoles.Description);   // hints, captions, legends, the line under a name (Fluent: caption 1)
    internal static TextStep TableCell { get; private set; } = new(12, Services.FontRoles.TableCell);       // text in table cells
    internal static TextStep TableHeader { get; private set; } = new(12, Services.FontRoles.TableHeader);   // column headers
    internal static TextStep Badge { get; private set; } = new(12, Services.FontRoles.Badge);               // chips, status pills, counts
    internal static TextStep ChartLabel { get; private set; } = new(10, Services.FontRoles.ChartLabel);     // axis ticks, graph times (Fluent: caption 2)
    internal static TextStep MenuSection { get; private set; } = new(10, Services.FontRoles.MenuSection);   // side menu section labels
    internal static TextStep Path { get; private set; } = new(12, Services.FontRoles.Path);                  // paths, commands, config keys (code font)

    // Old names, until every place in the views names its own role
    internal static TextStep Tiny => ChartLabel;
    internal static TextStep Caption => Description;
    internal static TextStep Small => TableCell;
    internal const double Body = 14;                             // default (Fluent: body 1)
    internal static double Subtitle { get; private set; } = 16;  // card titles (Fluent: subtitle 2)
    internal static double Title { get; private set; } = 20;     // section titles inside a page (Fluent: subtitle 1)
    internal static double Page { get; private set; } = 24;      // page titles (H1) (Fluent: title 3)
    internal static double Display { get; private set; } = 32;   // big numbers on cards (Fluent: title 1)

    /// <summary>
    /// Sets the six steps from the font settings, each as its size at a 14 px Body (<see cref="W.Size"/> scales it back): Subtitle is Card title, Title a quarter
    /// larger, Page is Page title and Display is Figure; the others are the roles of the same name. With the default settings they are Fluent's 16, 20, 24, 24, 12 and 10.
    /// </summary>
    internal static void Apply(Services.FontRuleSet fonts, double body)
    {
        double Of(string role) => fonts.Resolve(role).Size * 14 / body;
        TextStep Step(string role) => new(Of(role), role);
        Description = Step(Services.FontRoles.Description);
        TableCell = Step(Services.FontRoles.TableCell);
        TableHeader = Step(Services.FontRoles.TableHeader);
        Badge = Step(Services.FontRoles.Badge);
        ChartLabel = Step(Services.FontRoles.ChartLabel);
        MenuSection = Step(Services.FontRoles.MenuSection);
        Path = Step(Services.FontRoles.Path);
        Subtitle = Of(Services.FontRoles.CardTitle);
        Title = Math.Round(Subtitle * 1.25, 1);
        Page = Of(Services.FontRoles.PageTitle);
        Display = Of(Services.FontRoles.Figure);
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
