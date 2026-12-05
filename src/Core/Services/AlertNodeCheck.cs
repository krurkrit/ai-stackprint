// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// One condition or group of a rule, checked with a reading (<see cref="AlertRules.Preview"/>): <paramref name="Met"/> true or false, null when it is left
/// out (the app has no such window and the condition says to skip it); <paramref name="Now"/> is its value now in words.
/// </summary>
public sealed record AlertNodeCheck(bool? Met, string Now);
