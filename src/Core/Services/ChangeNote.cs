// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What the caller says about a change it asks for, kept in its record (<see cref="ChangeRecord"/>).</summary>
/// <param name="App">The app whose files change, as shown ("Claude Code").</param>
/// <param name="Item">What changes ("settings.json", "code-review").</param>
/// <param name="What">How, as shown ("cleanupPeriodDays set to 90 (Health › Set to 90 days)").</param>
public sealed record ChangeNote(string App, string Item, string What);
