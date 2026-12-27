// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AiStackprint.Services;

internal partial class ClaudeSessionParser
{
    /// <summary>"command hook", "command hook 2": newer versions of Claude Code often write this in place of the command, so the log does not say which hook ran.</summary>
    [GeneratedRegex(@"^\w* ?hook(?: \d+)?$")]
    private static partial Regex NoCommand();

    /// <summary>One hook run in an attachment line: null when the line is another attachment. The command has its secret-looking parts hidden.</summary>
    internal static (string Event, string Command, bool Failed)? HookRun(JsonElement line)
    {
        var a = line.Get("attachment");
        bool? failed = a.Str("type") switch
        {
            "hook_success" or "hook_blocking_error" => false,                      // blocking a tool is what a guard hook is for
            "hook_non_blocking_error" or "hook_cancelled" or "hook_error_during_execution" => true,   // cancelled: it ran past its time
            "async_hook_response" => a.Get("exitCode") is { ValueKind: JsonValueKind.Number } code && code.GetDouble() != 0,
            _ => null
        };
        if (failed is not { } bad || a.Str("hookEvent") is not { Length: > 0 } ev)
        {
            return null;
        }

        var command = a.Str("command");
        return (ev, NoCommand().IsMatch(command) ? "" : ConfigJson.Mask(command), bad);
    }

    /// <summary>
    /// Counts hook runs. A tool call can run several, so a long session has thousands: they are summed by session, hour and hook. A continued session has the
    /// old lines again with the first session's id, so both files give the same groups, and the reader keeps the larger one of each.
    /// </summary>
    private sealed class HookRuns
    {
        private const double MostMs = 24 * 60 * 60 * 1000;   // a longer time is not one
        private readonly DateTime _after;
        private readonly Dictionary<string, ItemUse> _groups = [];
        private readonly HashSet<string> _seen = [];

        public HookRuns(DateTime after)
        {
            _after = after;
            To = after;
        }

        public DateTime To { get; private set; }

        public IEnumerable<ItemUse> Uses => _groups.Values;

        public void Add(JsonElement line, DateTime time, string project)
        {
            if (time <= _after || HookRun(line) is not { } run || (line.Str("uuid") is { Length: > 0 } id && !_seen.Add(id)))
            {
                return;   // read before, not a hook, or the same line twice
            }

            To = time > To ? time : To;
            var name = ItemUse.HookName(run.Event, run.Command);
            var took = line.Get("attachment").Get("durationMs") is { ValueKind: JsonValueKind.Number } d && d.GetDouble() is >= 0 and < MostMs and var ms ? new UseTime((long)ms, 1, (long)ms) : null;
            Count(ItemUse.Hook, name, line.Str("sessionId"), time, project, took);
            if (run.Failed)
            {
                Count(ItemUse.HookFailed, name, line.Str("sessionId"), time, project, null);
            }
        }

        private void Count(string kind, string name, string session, DateTime time, string project, UseTime? took)
        {
            var id = string.Join('|', session, time.ToString("yyyyMMddHH", CultureInfo.InvariantCulture), kind, name);
            _groups[id] = _groups.TryGetValue(id, out var u) ? u with { Count = u.Count + 1, Time = UseTime.Sum([u.Time, took]) } : new(DateOnly.FromDateTime(time), kind, name, project, 1, id, Time: took);
        }
    }
}
