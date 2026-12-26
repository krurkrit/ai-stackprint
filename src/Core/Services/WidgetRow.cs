// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One limit window in the usage widget. <paramref name="Pace"/>: where an even pace would be now (0–100), null when the window's length is not known.</summary>
public record WidgetRow(string Window, double Used, double? Pace, Phrase? Line, bool Warns);
