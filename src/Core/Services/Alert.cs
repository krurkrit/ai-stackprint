// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <param name="Key">Sent at most once per key (<see cref="UiState.AlertsSent"/>).</param>
/// <param name="Pause">The alert has a "Pause alerts for 1 hour" button. A click on the alert itself opens the app's page.</param>
public record Alert(AlertKind Kind, string Key, string AppId, string Title, string Text, bool Pause);
