// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Overrides">The lower-priority levels that set the same key and lose; null when none.</param>
public record ClaudeSetting(string Key, string Value, string Level, string File, string? Overrides);
