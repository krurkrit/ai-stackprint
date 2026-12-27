// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Health findings from what the session logs say: hooks that fail or are slow (the last <see cref="Days"/> days) and skills, servers and plugins nobody used (90 days). Made when the
/// Health page shows, as they need the logs. A hook the log does not name gets none, and neither does an app that logs nothing.
/// </summary>
public static partial class UseFindings
{
    /// <summary>The buttons of the rows (<see cref="HealthIssue.Fix"/>).</summary>
    public const string LastError = "hook-error", ShowTime = "hook-time", Review = "unused-skills", ReviewServers = "unused-servers", ReviewPlugins = "unused-plugins";

    /// <summary>The area of the hook rows.</summary>
    public const string HooksArea = "Hooks";

    /// <summary>The period of the hook findings.</summary>
    public const int Days = 30;

    private const int FewestRuns = 3, FewestFailures = 5, FailurePercent = 10, FewestTimed = 10, SlowToolMs = 1000, SlowMs = 5000;

    public static List<HealthIssue> Hooks(IReadOnlyDictionary<Hook, HookUse> hooks, DateOnly today)
    {
        var from = today.AddDays(1 - Days);
        var res = new List<HealthIssue>();
        foreach (var (h, use) in hooks)
        {
            void Add(Phrase text, bool warning, string button) => res.Add(new(HooksArea, h.EventLabel, h.Apps[0], new(text, warning)) { Hook = h, Fix = button });
            if (Failing(use, from, today) is { } failing)
            {
                Add(failing, true, LastError);
            }

            if (Slow(h, use, from) is { } slow)
            {
                Add(slow, false, ShowTime);
            }
        }

        return res;
    }

    /// <summary>A row per app for the skills "Remove unused" offers.</summary>
    /// <param name="installed">The day a skill came on this computer; null when it cannot be read.</param>
    public static List<HealthIssue> Skills(IReadOnlyDictionary<Item, UseHistory> skills, DateOnly today, Func<Item, DateOnly?> installed) =>
        [.. Unused(skills, today, installed).GroupBy(i => i.App).Select(g =>
        {
            var tokens = g.Sum(SkillCheck.ListTokens);
            var text = tokens > 0 ? Phrase.Of("finding.skill.unused", ("count", g.Count()), ("days", ItemUseReader.Days), ("tokens", tokens)) : Phrase.Of("finding.skill.unused.free", ("days", ItemUseReader.Days));
            return new HealthIssue("Skills", "", g.Key, new(text, false)) { Items = [.. g], Fix = Review };
        })];

    /// <summary>The skills not used on any of the last 90 days, all of them counted, that can be removed here.</summary>
    public static IEnumerable<Item> Unused(IReadOnlyDictionary<Item, UseHistory> skills, DateOnly today, Func<Item, DateOnly?> installed) =>
        skills.Where(s => s.Key.Kind == "Skill" && SkillManager.CannotRemove(s.Key) == null && s.Value.Unused(today, installed(s.Key))).Select(s => s.Key);

    private static Phrase? Failing(HookUse use, DateOnly from, DateOnly today)
    {
        var (runs, failed) = (use.Runs.Count(from), use.Failed.Count(from));
        if (failed == 0 || use.Failed.Last != use.Runs.Last)
        {
            return null;   // on the last day it ran, it worked: fixed
        }

        if (failed == runs && runs >= FewestRuns)
        {
            var last = (today.DayNumber - use.Runs.Last!.Value.DayNumber) switch
            {
                <= 0 => Phrase.Of("finding.hook.last.today"),
                1 => Phrase.Of("finding.hook.last.yesterday"),
                var n => Phrase.Of("finding.hook.last.days", ("count", n))
            };
            return Phrase.Of(use.AtLeast(from) ? "finding.hook.failsAlways.named" : "finding.hook.failsAlways", ("count", runs), ("days", Days), ("last", last));
        }

        return failed >= FewestFailures && 100 * failed >= FailurePercent * runs
            ? Phrase.Of("finding.hook.failsOften", ("failed", failed), ("runs", runs), ("percent", 100 * failed / runs), ("days", Days)) : null;
    }

    private static Phrase? Slow(Hook h, HookUse use, DateOnly from)
    {
        if (use.Runs.Time(from) is not { Runs: >= FewestTimed } time)
        {
            return null;
        }

        var (id, limit) = h.Event switch
        {
            "PreToolUse" => ("finding.hook.slow.beforeTool", SlowToolMs),
            "PostToolUse" or "PostToolUseFailure" or "PostToolBatch" => ("finding.hook.slow.afterTool", SlowToolMs),
            "SessionStart" => ("finding.hook.slow.sessionStart", SlowMs),
            _ => ("finding.hook.slow", SlowMs)
        };
        return time.Average >= limit ? Phrase.Of(id, ("average", UseTime.Text(time.Average)), ("total", UseTime.Text(time.Ms)), ("days", Days)) : null;
    }
}
