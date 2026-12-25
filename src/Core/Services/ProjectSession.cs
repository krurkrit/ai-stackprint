// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// One session of a project: its log file with the sub-agents' files counted in. The buckets and edits are those of the period asked for; the cost is
/// worked out from them when shown, so a changed price needs no new read.
/// </summary>
/// <param name="App">The app's id.</param>
/// <param name="Path">The session's own log file.</param>
/// <param name="Folder">The folder it was started in, as the log writes it (a worktree stays a worktree); null when the log does not say.</param>
/// <param name="Account">The sign-in it belongs to (<see cref="Models.LogFile.Account"/>); null: the app's own.</param>
/// <param name="Start">Its first reply, <paramref name="End"/> its last.</param>
/// <param name="Minutes">Time in use, pauses over 30 minutes counted as 30 (<see cref="SessionSpan.Active"/>).</param>
public sealed record ProjectSession(string App, string Path, string? Folder, string? Account, DateTime Start, DateTime End, double Minutes, IReadOnlyList<UsageBucket> Buckets, IReadOnlyList<LineEdit> Edits)
{
    /// <summary>Input, output and cache writes (cache reads apart, as everywhere).</summary>
    public long Tokens => ProjectUse.TokensOf(Buckets);

    public decimal? Cost => AppUsage.CostOf(Buckets);
}
