// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>The size (px) or weight of a font setting: its own value, the parent's, or the parent's plus <see cref="Value"/>.</summary>
public sealed class FontNumberRule
{
    /// <summary>Empty: by default own value without a parent, linked with one (see <see cref="FontRule.Of(FontNumberRule)"/>).</summary>
    public FontMode? Mode { get; set; }
    public double? Value { get; set; }
    public FontLimit? Limit { get; set; }
}
