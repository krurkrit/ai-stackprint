// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Warning">false = a guideline (information), true = likely broken or cut off.</param>
public record Finding(string Text, bool Warning = true);
