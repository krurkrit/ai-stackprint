// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// A rule checked with an app's last reading, for the rule editor: each condition and group (by reference) and the alert it would send now, whatever
/// was sent already and whatever the active hours. <paramref name="Alert"/> is null when it would not send.
/// </summary>
public sealed record AlertPreview(DateTime At, IReadOnlyDictionary<AlertNode, AlertNodeCheck> Checks, Alert? Alert);
