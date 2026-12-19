// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <param name="Key">Sent at most once per key (<see cref="UiState.AlertsSent"/>).</param>
/// <param name="Pause">The alert has a "Pause alerts for 1 hour" button. A click on the alert itself opens the app's page.</param>
/// <param name="Note">The rule's note, shown under the text.</param>
/// <param name="Silent">The rule's sound is off.</param>
public record Alert(AlertKind Kind, string Key, string AppId, string Title, string Text, bool Pause, string? Note = null, bool Silent = false)
{
    /// <summary>The page a click opens (<c>Project:&lt;path&gt;</c>); null: the app's usage page (the main page with no app).</summary>
    public string? Page { get; init; }

    /// <summary>A button that opens the same page as a click ("Open Codex"); null: none.</summary>
    public string? Open { get; init; }
}
