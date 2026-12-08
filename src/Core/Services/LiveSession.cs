// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Used">Tokens the last request sent: new input and what the cache held.</param>
/// <param name="Window">The model's context window; null when the model data has none.</param>
public record LiveSession(string Path, string Project, string Model, long Used, long? Window, DateTime Modified)
{
    /// <summary>From here on the card warns: agents compact the context when it is nearly full.</summary>
    public const double WarnAt = 80;

    public double? Percent => Window is > 0 ? 100.0 * Used / Window.Value : null;
}
