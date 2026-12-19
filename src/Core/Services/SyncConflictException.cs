// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A copy Agents sync was about to write changed on disk after the page showed it: nothing was written, and a reload shows it as it is now.</summary>
public sealed class SyncConflictException(string message) : IOException(message);
