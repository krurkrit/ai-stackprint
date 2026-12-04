// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using static AiStackprint.Services.ContextBudget;

namespace AiStackprint.Services;

/// <summary>
/// Cursor (cursor.com/docs/rules): .cursor/rules/*.mdc by alwaysApply / globs / description, AGENTS.md, legacy .cursorrules.
/// A plain .md in .cursor/rules is ignored. Rules should stay under 500 lines.
/// </summary>
internal class CursorContext : IContextRule
{
    public string Id => "cursor";
    internal const int RuleLines = 500;

    public ContextReport Read(string project, string start, string home)
    {
        var files = new List<ContextFile>();
        var findings = new List<Finding>();
        var rules = Path.Combine(project, ".cursor", "rules");
        foreach (var f in FilesIn(rules, "*.mdc"))
        {
            var doc = SkillDoc.Parse(ReadText(f));
            string globs = doc.Get("globs"), desc = doc.Get("description");
            var (load, note) = doc.Get("alwaysApply").Equals("true", StringComparison.OrdinalIgnoreCase) ? (LoadWhen.Always, "alwaysApply")
                : globs != "" ? (LoadWhen.Conditional, "For " + globs)
                : desc != "" ? (LoadWhen.AgentDecides, "The agent decides from its description")
                : (LoadWhen.Manual, "Only when you @mention it");
            files.Add(Measure(f, load, null, note) with { Patterns = load == LoadWhen.Conditional ? Glob.Split(globs) : null });
            if (doc.Lines > RuleLines)
            {
                findings.Add(new($"{Path.GetFileName(f)} has {doc.Lines:N0} lines; Cursor suggests under {RuleLines}.", false));
            }
        }
        foreach (var f in FilesIn(rules, "*.md"))
        {
            files.Add(Measure(f, LoadWhen.Ignored, null, "Ignored: rules need the .mdc extension"));
            findings.Add(new($"{Path.GetFileName(f)} in .cursor/rules is ignored: rules need the .mdc extension (or move it to AGENTS.md)."));
        }
        var agents = Path.Combine(project, "AGENTS.md");
        if (File.Exists(agents))
        {
            files.Add(Measure(agents, LoadWhen.Always));
        }

        var legacy = Path.Combine(project, ".cursorrules");
        if (File.Exists(legacy))
        {
            files.Add(Measure(legacy, LoadWhen.Always, null, "Deprecated: move to .cursor/rules"));
            findings.Add(new(".cursorrules is deprecated; move it into .cursor/rules as .mdc files.", false));
        }
        return new ContextReport(Id, "characters", null, null, files, findings);
    }
}
