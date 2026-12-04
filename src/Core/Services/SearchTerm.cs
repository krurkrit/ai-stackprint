// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One part of a search: a word or quoted phrase, for every field (<see cref="Field"/> null) or for one field.</summary>
/// <param name="Text">Lower case.</param>
/// <param name="Exact">Written in quotes after a field (author:"Jane Doe"): the whole value must match.</param>
public sealed record SearchTerm(string? Field, string Text, bool Exact);
