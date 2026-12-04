// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>
/// One font setting (Body, Headings, …): family, size and weight, optionally linked to a <see cref="Parent"/> setting.
/// Labels are not stored. A field with no mode is <see cref="FontMode.Set"/> when there is no parent and <see cref="FontMode.Link"/> when there is one, so only a different mode is written.
/// <see cref="Parent"/> is empty for none; it is written only when it differs from the default (then an empty one turns a default parent off).
/// </summary>
public sealed class FontRule
{
    public string Parent { get; set; } = "";
    public FontFamilyRule Family { get; set; } = new();
    public FontNumberRule Size { get; set; } = new();
    public FontNumberRule Weight { get; set; } = new();

    /// <summary>How a field gets its value: its mode, or the default one for this setting.</summary>
    public FontMode Of(FontFamilyRule field) => field.Mode ?? DefaultMode();

    public FontMode Of(FontNumberRule field) => field.Mode ?? DefaultMode();

    private FontMode DefaultMode() => Parent.Length > 0 ? FontMode.Link : FontMode.Set;
}
