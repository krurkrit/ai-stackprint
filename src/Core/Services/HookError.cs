// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>How a hook failed, read from the session log when it is asked for: what a hook printed is never kept.</summary>
/// <param name="ExitCode">Null when it was stopped for running too long.</param>
public sealed record HookError(DateTime At, int? ExitCode, string Output)
{
    private const int MostOutput = 2000;

    /// <summary>The last failure of a hook in a session log; null when the file has none (any more).</summary>
    /// <param name="command">As <see cref="ItemUse.HookName"/> has it: empty for a run without a command.</param>
    public static HookError? Last(string path, string ev, IReadOnlyCollection<string> command)
    {
        HookError? last = null;
        foreach (var e in LogParsers.Json(LogParsers.UntilFound(LogReader.Utf8Lines(path, long.MaxValue), [], true, "\"hookEvent\""u8.ToArray())))
        {
            if (e.Time() is { } time && ClaudeSessionParser.HookRun(e) is { Failed: true } run && run.Event.Equals(ev, StringComparison.OrdinalIgnoreCase) && command.Contains(run.Command))
            {
                var a = e.Get("attachment");
                var output = ConfigJson.Mask((a.Str("stderr") is { Length: > 0 } err ? err : a.Str("stdout")).Trim());
                last = new(time, a.Get("exitCode") is { ValueKind: JsonValueKind.Number } code ? (int)code.GetDouble() : null, output.Length > MostOutput ? output[..MostOutput] + "…" : output);
            }
        }

        return last;
    }
}
