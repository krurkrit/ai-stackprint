// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Url">Set for links.</param>
public record MdSpan(string Text, bool Bold, bool Italic, bool Code, string? Url);
