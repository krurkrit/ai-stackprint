// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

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
        void Add(string path, LoadWhen load, Phrase? note = null)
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
                Add(m, LoadWhen.Always, Phrase.Of("context.note.managed"));
            }
        }

        var claudeHome = ClaudeMemory.Home(home);
        Add(Path.Combine(claudeHome, "CLAUDE.md"), LoadWhen.Always, Phrase.Of("context.note.user"));
        Rules(Path.Combine(claudeHome, "rules"), Phrase.Of("context.note.userRule"));
        foreach (var dir in Ancestors(start))
        {
            Add(Path.Combine(dir, "CLAUDE.md"), LoadWhen.Always);
            Add(Path.Combine(dir, ".claude", "CLAUDE.md"), LoadWhen.Always);
            Add(Path.Combine(dir, "CLAUDE.local.md"), LoadWhen.Always, Phrase.Of("context.note.localPersonal"));
        }
        var (agents, agentsBelow) = Agents(start, claudeHome);
        foreach (var f in agents.Where(f => File.Exists(f) && seen.Add(Path.GetFullPath(f))))
        {
            files.Add(Measure(f, LoadWhen.Always));
        }

        Rules(Path.Combine(project, ".claude", "rules"), Phrase.Of("context.note.projectRule"));
        Memory(Path.Combine(ClaudeMemory.Folder(start, home), ClaudeMemory.IndexName));
        foreach (var f in Below(start, ["CLAUDE.md", "CLAUDE.local.md"]))
        {
            Add(f, LoadWhen.OnDemand, Phrase.Of("context.note.claudeReads"));
        }

        foreach (var f in agentsBelow.Where(f => seen.Add(Path.GetFullPath(f))))
        {
            files.Add(Measure(f, LoadWhen.OnDemand, null, Phrase.Of("context.note.claudeReads")));
        }

        foreach (var f in files.Where(f => f.Chars > WarnChars))
        {
            findings.Add(new(Phrase.Of("finding.context.claude.large", ("file", Path.GetFileName(f.Path)), ("characters", f.Chars), ("limit", WarnChars))));
        }

        var report = new ContextReport(Id, "characters", WarnChars, Phrase.Of("context.limit.claude"), files, findings);
        if (report.AlwaysTotal > WarnChars && !files.Any(f => f.Chars > WarnChars))
        {
            findings.Add(new(Phrase.Of("finding.context.claude.total", ("characters", report.AlwaysTotal), ("limit", WarnChars)), false));
        }

        return report;

        void Rules(string dir, Phrase note)
        {
            foreach (var f in FilesIn(dir, "*.md"))
            {
                var paths = SkillDoc.Parse(ReadText(f)).Get("paths");
                Add(f, paths == "" ? LoadWhen.Always : LoadWhen.Conditional, paths == "" ? note : Phrase.Of("context.note.ruleFor", ("rule", note), ("patterns", paths)));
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

            var full = Measure(path, LoadWhen.Always, null, Phrase.Of("context.note.autoMemory", ("lines", MemoryLines)));
            var kept = string.Join('\n', ReadText(path).Split('\n').Take(MemoryLines));
            files.Add(full with { Kept = Math.Min(Math.Min(kept.Length, full.Chars), MemoryBytes) });
        }
    }

    private static bool PathOk(string p) => Path.IsPathRooted(p) && (OperatingSystem.IsWindows() ? p.Contains(':') : !p.Contains(':'));
}
