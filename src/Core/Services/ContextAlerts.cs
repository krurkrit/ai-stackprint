// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// The "instructions" alert rules (<see cref="AlertRuleCheck.InstructionsEvent"/>): after the projects' checks, a project whose instruction files
/// (the chain one start folder loads) reach the rule's share of an app's limit. Once per chain and level (near, then over); a chain that drops
/// under the share alerts again the next time it reaches it. One alert per project, its chains in the text.
/// </summary>
public static class ContextAlerts
{
    private const int Shown = 3;
    private static readonly CultureInfo _en = CultureInfo.InvariantCulture;

    /// <param name="uses">How full each limit is, for the apps each project uses (<see cref="ProjectApps"/>).</param>
    /// <param name="sent">The keys already sent (<see cref="UiState.AlertsSent"/>); gets the new ones and loses those that dropped under the share.</param>
    /// <param name="changed"><paramref name="sent"/> changed and should be saved.</param>
    public static List<Alert> Check(Settings s, IReadOnlyList<ContextUse> uses, Func<string, string> appName, IDictionary<string, DateTime> sent,
        DateTime? pausedUntilUtc, DateTime nowLocal, DateTime nowUtc, out bool changed)
    {
        changed = false;
        var send = new List<Alert>();
        if (!s.AlertsEnabled)
        {
            return send;
        }

        var paused = pausedUntilUtc is { } p && p > nowUtc;
        foreach (var rule in s.AlertRules.Where(r => r.On && r.Event == AlertRuleCheck.InstructionsEvent))
        {
            if (paused || (rule.Hours ?? s.AlertHours).Muted(nowLocal))
            {
                continue;   // checked again after the next scan
            }

            var due = Due(rule, uses).Select(u => (Use: u, Key: Key(rule, u))).ToList();
            var prefix = $"ctx|{rule.Id}|";
            foreach (var gone in sent.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal) && !due.Exists(d => d.Key == k)).ToList())
            {
                sent.Remove(gone);   // under the share again: the next time it reaches it, it alerts
                changed = true;
            }

            var fresh = due.Where(d => !sent.ContainsKey(d.Key)).ToList();
            foreach (var d in due)
            {
                sent[d.Key] = nowUtc;   // still due: kept, so it is not dropped as old and sent again
            }

            changed |= fresh.Count > 0;
            send.AddRange(fresh.GroupBy(d => d.Use.Project).Select(g => Make(rule, g.Select(d => d.Use).ToList(), g.First().Key, appName)));
        }

        return send;
    }

    /// <summary>The uses <paramref name="rule"/> is about now: its app (or all), at its share or more, the fullest first.</summary>
    public static List<ContextUse> Due(AlertRule rule, IEnumerable<ContextUse> uses)
    {
        var share = rule.Percent ?? AlertRuleCheck.DefaultPercent;
        return [.. uses.Where(u => (rule.App == AlertRules.AllApps || rule.App == u.AppId) && u.Percent >= share).OrderByDescending(u => u.Percent)];
    }

    /// <summary>What <paramref name="rule"/> would send now for the fullest project it is about (no key kept), and how many projects it is about; null when none.</summary>
    public static (Alert Alert, int Projects)? Preview(AlertRule rule, IReadOnlyList<ContextUse> uses, Func<string, string> appName)
    {
        var groups = Due(rule, uses).GroupBy(u => u.Project).ToList();
        return groups.Count == 0 ? null : (Make(rule, [.. groups[0]], "", appName), groups.Count);
    }

    private static string Key(AlertRule rule, ContextUse u) => $"ctx|{rule.Id}|{u.Project}|{u.AppId}|{u.Start}|{(u.Level == ContextLevel.Over ? "over" : "near")}";

    private static Alert Make(AlertRule rule, List<ContextUse> uses, string key, Func<string, string> appName)
    {
        var project = Path.GetFileName(uses[0].Project.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var lines = uses.OrderByDescending(u => u.Percent).Take(Shown).Select(u => Line(u, appName)).ToList();
        if (uses.Count > Shown)
        {
            lines.Add(Phrase.Of("alert.instructions.more", ("count", uses.Count - Shown)));
        }

        return new Alert(AlertKind.Rule, key, uses[0].AppId, AlertRules.Title(Phrase.Raw(project), rule, Phrase.Of("alert.instructions")), Phrase.Lines([.. lines]), Pause: true, rule.Note, Silent: !rule.Sound)
        {
            Page = "Project:" + uses[0].Project
        };
    }

    /// <summary>"Codex CLI from services/api: 27,900 of 32,768 bytes (85%)", or "… over the limit (112%)".</summary>
    public static Phrase Line(ContextUse u, Func<string, string> appName)
    {
        var app = ContextBudget.Same(u.Start, u.Project) ? Phrase.Raw(appName(u.AppId))
            : Phrase.Of("alert.instructions.from", ("app", appName(u.AppId)), ("folder", Path.GetRelativePath(u.Project, u.Start).Replace(Path.DirectorySeparatorChar, '/')));
        var pct = u.Percent.ToString("0", _en);
        var unit = u.Unit == "bytes" ? Phrase.Of("unit.bytes") : Phrase.Of("unit.characters");
        return u.Level == ContextLevel.Over
            ? Phrase.Of("alert.instructions.line.over", ("app", app), ("used", u.Used), ("limit", u.Limit), ("unit", unit), ("percent", pct))
            : Phrase.Of("alert.instructions.line", ("app", app), ("used", u.Used), ("limit", u.Limit), ("unit", unit), ("percent", pct));
    }
}
