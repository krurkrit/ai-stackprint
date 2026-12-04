// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>The family of a font setting: its own name, or the parent's.</summary>
public sealed class FontFamilyRule
{
    /// <summary>Empty: by default own value without a parent, linked with one (see <see cref="FontRule.Of(FontFamilyRule)"/>).</summary>
    public FontMode? Mode { get; set; }
    public string? Value { get; set; }
}
