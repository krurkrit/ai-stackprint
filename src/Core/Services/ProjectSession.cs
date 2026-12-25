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
/// <param name="Efforts">The effort levels of the whole session in the order used, one when it never changed; null or empty when the log does not say.</param>
public sealed record ProjectSession(string App, string Path, string? Folder, string? Account, DateTime Start, DateTime End, double Minutes, IReadOnlyList<UsageBucket> Buckets, IReadOnlyList<LineEdit> Edits,
    IReadOnlyList<string>? Efforts = null)
{
    /// <summary>Input, output and cache writes (cache reads apart, as everywhere).</summary>
    public long Tokens => ProjectUse.TokensOf(Buckets);

    public decimal? Cost => AppUsage.CostOf(Buckets);

    /// <summary>The name of the Claude worktree it was started in (<c>&lt;repo&gt;/.claude/worktrees/&lt;name&gt;</c>); null for none.</summary>
    public string? Worktree
    {
        get
        {
            const string at = "/.claude/worktrees/";
            var folder = Folder?.Replace('\\', '/') ?? "";
            return folder.IndexOf(at, StringComparison.OrdinalIgnoreCase) is >= 0 and var i ? folder[(i + at.Length)..].Split('/')[0] : null;
        }
    }
}
