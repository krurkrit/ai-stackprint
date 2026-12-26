// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Models;

/// <summary>One way an app signs in (its sources that share a label) and what was found: <see cref="Now"/> is one of <see cref="Services.KeyScan.States"/>.</summary>
public sealed record KeyRow(string App, string How, string Label, IReadOnlyList<KeyFinding> Found, string Now, Phrase? Note, bool Warn);
