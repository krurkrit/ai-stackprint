// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>The status, danger, highlight and diff colors a theme has by default (what Appearance › Colors shows as the placeholder of each row).</summary>
internal static partial class Theme
{
    /// <summary>Success, warning and error text and marks, the danger fill, the new-line fill and ring, and the changed, added and removed tints.</summary>
    internal sealed record StatusDefaults(
        Color SuccessText, Color WarningText, Color ErrorText, Color SuccessMark, Color WarningMark, Color ErrorMark, Color Danger,
        Color NewLine, Color NewLineRing, Color Changed, Color Added, Color Removed);

    /// <summary>A theme's own colors for these rows; the changed tint follows the theme's own accent.</summary>
    internal static StatusDefaults Statuses(bool dark)
    {
        var p = dark ? _dark : _light;
        return new StatusDefaults(
            C(p.States.SuccessText), C(p.States.WarningText), C(p.States.DangerText),
            C(p.States.SuccessMark), C(p.States.WarningMark), C(p.States.DangerMark), C(DangerFill),
            A(C(Warning), p.HighlightAlpha), C(dark ? Warning : OrangeAccent),
            A(C(p.Primary), dark ? .3 : .2), A(C(p.States.SuccessMark), dark ? .3 : .25), A(C(Warning), dark ? .3 : .4));
    }
}
