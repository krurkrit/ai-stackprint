// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>Asks for the part of the log before (<see cref="Earlier"/>) or after (<see cref="Later"/>) the one shown; null where there is none.</summary>
/// <param name="File">The file shown (its steps have no <see cref="LogEntry.Source"/>): named where the parts of a text log meet.</param>
internal sealed record Paging(Action? Earlier, Action? Later, string? File = null, string? EarlierLabel = null, string? LaterLabel = null);
