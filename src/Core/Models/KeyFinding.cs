// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Models;

/// <summary>
/// Where one credential was found: a variable name or file, and which kind of place (<see cref="Where"/>: Windows user variable, export line, …).
/// Never the value: no member can hold it.
/// </summary>
public sealed record KeyFinding(string Name, string? Path, int Line, Phrase Where, bool PlainText);
