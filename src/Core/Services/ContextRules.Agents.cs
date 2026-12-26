// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using static AiStackprint.Services.ContextBudget;

namespace AiStackprint.Services;

/// <summary>
/// Windsurf (now Devin Desktop; docs.devin.ai/desktop/cascade/memories): global_rules.md always; workspace rules in .devin/rules and
/// .windsurf/rules by their trigger (always_on, glob with globs, model_decision, manual); AGENTS.md, AGENTS.local.md and AGENT.md as always-on
/// rules in the workspace root and each folder down to where the agent works. No size limit is documented now.
/// </summary>
internal sealed class WindsurfContext : IContextRule
{
    public string Id => "windsurf";

    public ContextReport Read(string project, string start, string home)
    {
        var files = new List<ContextFile>();
        var global = Path.Combine(home, ".codeium", "windsurf", "memories", "global_rules.md");
        if (File.Exists(global))
        {
            files.Add(Measure(global, LoadWhen.Always, null, Phrase.Of("context.note.globalRules")));
        }

        foreach (var dir in new[] { ".devin/rules", ".windsurf/rules" })
        {
            foreach (var f in FilesIn(Path.Combine(project, dir.Replace('/', Path.DirectorySeparatorChar)), "*.md"))
            {
                var doc = SkillDoc.Parse(ReadText(f));
                var globs = doc.Get("globs");
                var (load, note) = doc.Get("trigger").ToLowerInvariant() switch
                {
                    "always_on" => (LoadWhen.Always, Phrase.Raw("always_on")),
                    "glob" => (LoadWhen.Conditional, Phrase.Of("context.note.for", ("patterns", globs))),
                    "model_decision" => (LoadWhen.AgentDecides, Phrase.Of("context.note.agentDecides")),
                    "manual" => (LoadWhen.Manual, Phrase.Of("context.note.mention")),
                    _ => (LoadWhen.Manual, Phrase.Of("context.note.noTrigger")),
                };
                files.Add(Measure(f, load, null, note) with { Patterns = load == LoadWhen.Conditional && globs != "" ? Glob.Split(globs) : null });
            }
        }

        foreach (var dir in Chain(project, start))
        {
            foreach (var n in new[] { "AGENTS.md", "AGENTS.local.md", "AGENT.md" })
            {
                var f = Path.Combine(dir, n);
                if (File.Exists(f))
                {
                    files.Add(Measure(f, LoadWhen.Always, null, Phrase.Of("context.note.alwaysOn")));
                }
            }
        }

        return new ContextReport(Id, "characters", null, null, files, []);
    }
}
