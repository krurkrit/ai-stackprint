// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>
/// A size of the type scale (px at the 14 px base) with the font setting it belongs to, so a text helper that is given <c>TextSize.Description</c> or <c>TextSize.ChartLabel</c> also
/// applies that setting's family and weight (Description, Chart label...). It converts to a number and from one, so <c>TextSize.Body</c> and sizes worked out in code still work:
/// a size from a number has no role and uses Body's family and weight.
/// </summary>
internal readonly record struct TextStep(double Size, string? Role = null)
{
    public static implicit operator double(TextStep step) => step.Size;

    public static implicit operator TextStep(double size) => new(size);
}
