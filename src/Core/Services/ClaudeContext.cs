// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

using static AiStackprint.Services.ContextBudget;

namespace AiStackprint.Services;

/// <summary>
/// Claude Code (code.claude.com/docs/en/memory): CLAUDE.md, .claude/CLAUDE.md and CLAUDE.local.md from the start folder and every folder above it,
/// the user file and rules, managed policy, @imports (four hops), auto memory (first 200 lines or 25 KB) at launch; CLAUDE.md in sub-folders on demand;
/// rules with paths: front matter only for matching files. AGENTS.md and .claude/AGENTS.md stand in when no folder from the start folder up has a
/// CLAUDE.md of its own, or beside them with the instructionFiles setting (<c>ClaudeContext.Agents.cs</c>). Warns above 40,000 characters.
/// </summary>
internal partial class ClaudeContext : IContextRule
{
    public string Id => "claude";
    internal const int WarnChars = 40_000, MaxHops = 4, MemoryLines = 200, MemoryBytes = 25 * 1024;

    public ContextReport Read(string project, string start, string home)
    {
        var files = new List<ContextFile>();
        var findings = new List<Finding>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(string path, LoadWhen load, string? note = null)
        {
            if (!File.Exists(path) || !seen.Add(Path.GetFullPath(path)))
            {
                return;
            }

            files.Add(Measure(path, load, null, note));
            if (load is LoadWhen.Always or LoadWhen.OnDemand)
            {
                AddImports(path, home, project, MaxHops, files, findings, seen);
            }
        }
        foreach (var m in new[] { @"C:\Program Files\ClaudeCode\CLAUDE.md", "/Library/Application Support/ClaudeCode/CLAUDE.md", "/etc/claude-code/CLAUDE.md" })
        {
            if (PathOk(m))
            {
                Add(m, LoadWhen.Always, "Managed policy");
            }
        }

        var claudeHome = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") is { Length: > 0 } c ? c : Path.Combine(home, ".claude");
        Add(Path.Combine(claudeHome, "CLAUDE.md"), LoadWhen.Always, "User");
        Rules(Path.Combine(claudeHome, "rules"), "User rule");
        foreach (var dir in Ancestors(start))
        {
            Add(Path.Combine(dir, "CLAUDE.md"), LoadWhen.Always);
            Add(Path.Combine(dir, ".claude", "CLAUDE.md"), LoadWhen.Always);
            Add(Path.Combine(dir, "CLAUDE.local.md"), LoadWhen.Always, "Local (personal)");
        }
        var (agents, agentsBelow) = Agents(start, claudeHome);
        foreach (var f in agents.Where(f => File.Exists(f) && seen.Add(Path.GetFullPath(f))))
        {
            files.Add(Measure(f, LoadWhen.Always));
        }

        Rules(Path.Combine(project, ".claude", "rules"), "Project rule");
        Memory(Path.Combine(claudeHome, "projects", NotLetterOrDigit().Replace(start, "-"), "memory", "MEMORY.md"));
        foreach (var f in Below(start, ["CLAUDE.md", "CLAUDE.local.md"]))
        {
            Add(f, LoadWhen.OnDemand, "When Claude reads files in that folder");
        }

        foreach (var f in agentsBelow.Where(f => seen.Add(Path.GetFullPath(f))))
        {
            files.Add(Measure(f, LoadWhen.OnDemand, null, "When Claude reads a file in that folder"));
        }

        foreach (var f in files.Where(f => f.Chars > WarnChars))
        {
            findings.Add(new($"{Path.GetFileName(f.Path)} is {f.Chars:N0} characters; Claude Code warns above {WarnChars:N0} (\"Large CLAUDE.md will impact performance\")."));
        }

        var report = new ContextReport(Id, "characters", WarnChars, "Claude Code warns when its instruction files pass 40,000 characters. Imports still load at launch.", files, findings);
        if (report.AlwaysTotal > WarnChars && !files.Any(f => f.Chars > WarnChars))
        {
            findings.Add(new($"Instructions loaded at launch total {report.AlwaysTotal:N0} characters, over the {WarnChars:N0} Claude Code warns about.", false));
        }

        return report;

        void Rules(string dir, string note)
        {
            foreach (var f in FilesIn(dir, "*.md"))
            {
                var paths = SkillDoc.Parse(ReadText(f)).Get("paths");
                Add(f, paths == "" ? LoadWhen.Always : LoadWhen.Conditional, paths == "" ? note : $"{note} · for {paths}");
                if (paths != "" && files.Count > 0 && files[^1].Path == f)
                {
                    files[^1] = files[^1] with { Patterns = Glob.Split(paths) };
                }
            }
        }

        void Memory(string path)
        {
            if (!File.Exists(path))
            {
                return;
            }

            var full = Measure(path, LoadWhen.Always, null, $"Auto memory: first {MemoryLines} lines or 25 KB");
            var kept = string.Join('\n', ReadText(path).Split('\n').Take(MemoryLines));
            files.Add(full with { Kept = Math.Min(Math.Min(kept.Length, full.Chars), MemoryBytes) });
        }
    }

    private static bool PathOk(string p) => Path.IsPathRooted(p) && (OperatingSystem.IsWindows() ? p.Contains(':') : !p.Contains(':'));
    [GeneratedRegex("[^A-Za-z0-9]")]
    private static partial Regex NotLetterOrDigit();
}
