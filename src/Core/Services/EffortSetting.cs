// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One place that sets an effort level.</summary>
/// <param name="App">The app's id.</param>
/// <param name="Name">The skill, command or agent that sets it; null for a settings file.</param>
/// <param name="Detail">The key, and when it counts.</param>
/// <param name="Value">The level, as written.</param>
public sealed record EffortSetting(string App, string Level, Phrase? Name, string File, Phrase Detail, string Value);
