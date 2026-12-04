// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// One thing that decides what an agent may do without asking: a mode, an allow / ask / deny rule, a sandbox setting, or a hook that runs before a tool and can block it.
/// </summary>
/// <param name="Kind">Mode, Allow, Ask, Deny, Sandbox or Hook (<see cref="Permissions.Kinds"/>).</param>
/// <param name="Rule">The rule or setting as written (secret-looking parts hidden).</param>
public sealed record Permission(string Kind, string Rule, string File)
{
    public IReadOnlyList<string> Apps { get; init; } = [];
    public string Level { get; init; } = "User";
    public string? LevelLabel { get; init; }
    public string? Project { get; init; }
    /// <summary>What it means, in a few words; null when the rule says it.</summary>
    public string? Note { get; init; }
    /// <summary>Warning (runs anything without asking), Information (runs some things without asking) or None (<see cref="Permissions.Risks"/>).</summary>
    public string Risk { get; init; } = Permissions.None;
}
