// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;
using System.Text;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <param name="Area">Skills, Plugins or Projects.</param>
/// <param name="Subject">The skill, plugin, app or project it is about.</param>
public record HealthIssue(string Area, string Subject, string App, Finding Finding, Item? Item = null)
{
    /// <summary>The project folder, for issues of the Projects area.</summary>
    public string? Project { get; init; }
}

/// <summary>
/// Checks over the whole scan: each skill against the Agent Skills format (<see cref="SkillCheck"/>), the size of Claude Code's skill list,
/// skills with the same name at more than one level, plugins whose folder is missing and plugins that run programs. Read-only.
/// </summary>
public static class Health
{
    /// <param name="claudeModel">The model Claude Code used last (its window sets the skill-list budget); null: the documented fallback.</param>
    public static List<HealthIssue> Compute(IReadOnlyList<Item> items, string? claudeModel)
    {
        var res = new List<HealthIssue>();
        var listings = new Dictionary<string, Listing>(StringComparer.Ordinal);
        foreach (var s in items.Where(i => i.Kind == "Skill"))
        {
            Finding[] found;
            try { found = Checked(s.Path, listings); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                res.Add(new("Skills", s.Name, s.App, new("Cannot read: " + e.Message), s));
                continue;
            }
            res.AddRange(found.Select(f => new HealthIssue("Skills", s.Name, s.App, f, s)));
        }
        foreach (var g in items.Where(i => i.Kind == "Skill").GroupBy(i => (i.App, i.Name)).Where(g => g.Select(i => i.Level).Distinct().Count() > 1))
        {
            var levels = g.Select(i => i.Level).Distinct().OrderBy(Rank).ToList();
            res.Add(new("Skills", g.Key.Name, g.Key.App, new($"The same name is at {string.Join(", ", levels)} level; {levels[0]} is listed first.", false), g.OrderBy(i => Rank(i.Level)).First()));
        }

        // Claude Code keeps names and descriptions of the skills the agent may load in context, within a budget (1% of the window, 8,000 characters when it cannot tell)
        var listed = items.Where(i => i.Kind == "Skill" && i.App == "claude-code" && i.Invokers.Contains("Agent")).DistinctBy(i => i.Name).ToList();
        var chars = SkillCheck.ClaudeListing(listed.Select(i => (i.Name, i.Description)));
        var window = claudeModel != null ? ModelCatalog.Info(claudeModel)?.ContextWindow : null;
        var budget = SkillCheck.ClaudeListingBudget(window);
        if (chars > budget)
        {
            var of = window is > 0 ? $"about {budget:N0} characters, 1% of {claudeModel}'s {window:N0}-token window" : $"about 1% of the context window ({SkillCheck.ClaudeListingFallback:N0} characters when it cannot tell)";
            res.Add(new("Skills", "Claude Code skill list", "claude-code", new($"{listed.Count} skills the agent can load use about {chars:N0} characters of names and descriptions. " +
                $"Claude Code keeps {of} for this list and drops descriptions of the least-used skills first. " +
                "Set rarely used skills to name-only (skillOverrides) or raise skillListingBudgetFraction.")));
        }

        foreach (var p in items.Where(i => i.Kind == "Plugin"))
        {
            if (p.Path == "" || !Directory.Exists(p.Path))
            {
                res.Add(new("Plugins", p.Name, p.App, new("Listed as installed, but its folder is missing: " + (p.Path == "" ? "(no path)" : p.Path)), p));
                continue;
            }
            if (File.Exists(Path.Combine(p.Path, "hooks", "hooks.json")))
            {
                res.Add(new("Plugins", p.Name, p.App, new("Has hooks: runs commands on this computer when the app does certain things.", false), p));
            }

            if (File.Exists(Path.Combine(p.Path, ".mcp.json")))
            {
                res.Add(new("Plugins", p.Name, p.App, new("Starts MCP servers: programs that run on this computer.", false), p));
            }
        }
        foreach (var g in items.Where(i => i.Kind == "Plugin").GroupBy(i => (i.App, i.Name)).Where(g => g.Count() > 1))
        {
            res.Add(new("Plugins", g.Key.Name, g.Key.App, new($"Installed in {g.Count()} scopes: {string.Join(", ", g.Select(i => i.Scope ?? i.Level))}.", false), g.First()));
        }

        return res;
    }

    public static List<HealthIssue> Compute(IReadOnlyList<Item> items) => Compute(items, null);

    private sealed record Listing(string Hash, List<(string Rel, long Size, long Ticks)> Files);

    /// <summary>
    /// A skill's findings from the scan cache while neither the file nor its folder changed (links and nested references depend on the other files);
    /// otherwise read and checked again. Each folder is listed once per run.
    /// </summary>
    private static Finding[] Checked(string path, Dictionary<string, Listing> listings)
    {
        var dir = Path.GetDirectoryName(path) ?? "";
        if (!listings.TryGetValue(dir, out var l))
        {
            var files = SkillDoc.Entries(dir);
            var text = new StringBuilder();
            foreach (var (rel, size, ticks) in files)
            {
                text.Append(rel).Append('|').Append(size).Append('|').Append(ticks).Append('/');
            }

            listings[dir] = l = new(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())))[..32], files);
        }

        var name = Path.GetFileName(path);
        var entry = l.Files.Find(f => f.Rel.Equals(name, StringComparison.OrdinalIgnoreCase));
        var stamp = entry.Rel != null ? new FileStamp(path, entry.Size, entry.Ticks) : ScanCache.Stamp(path, new FileInfo(path).Length);   // not in the listing (over its limit): asked for itself
        return ScanCache.Skill(stamp, l.Hash, () => [.. SkillCheck.Check(path, SkillDoc.Read(path))]);
    }

    private static int Rank(string level)
    {
        var i = Array.IndexOf(["System", "Local", "Project", "User"], level);
        return i < 0 ? 9 : i;
    }
}
