// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What all apps together used in seven days.</summary>
/// <param name="Tokens">Input, output and cache writes, as the Usage page counts them.</param>
/// <param name="Sessions">Sessions with a reply in the seven days or before and after them; one that runs over into the next week counts in both.</param>
/// <param name="Days">On how many of the days something was used.</param>
/// <param name="PerDay">The tokens of each day.</param>
/// <param name="Projects">The folders the sessions ran in, the most tokens first, whether or not they are in the project list; a session whose log names none is left out.</param>
public sealed record WeekUse(long Tokens, int Sessions, int Days, long[] PerDay, IReadOnlyList<(string Name, long Tokens)> Projects);
