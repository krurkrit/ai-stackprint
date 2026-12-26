// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using static AiStackprint.Services.ContextBudget;

namespace AiStackprint.Services;

/// <summary>GitHub Copilot: .github/copilot-instructions.md and the nearest AGENTS.md always; .github/instructions/*.instructions.md by their applyTo pattern.</summary>
internal class CopilotContext : IContextRule
{
    public string Id => "copilot";

    public ContextReport Read(string project, string start, string home)
    {
        var files = new List<ContextFile>();
        var main = Path.Combine(project, ".github", "copilot-instructions.md");
        if (File.Exists(main))
        {
            files.Add(Measure(main, LoadWhen.Always, null, Phrase.Of("context.note.repository")));
        }

        if (Chain(project, start).AsEnumerable().Reverse().Select(d => Path.Combine(d, "AGENTS.md")).FirstOrDefault(File.Exists) is { } agents)
        {
            files.Add(Measure(agents, LoadWhen.Always, null, Phrase.Of("context.note.nearest")));
        }

        foreach (var f in FilesIn(Path.Combine(project, ".github", "instructions"), "*.instructions.md"))
        {
            var apply = SkillDoc.Parse(ReadText(f)).Get("applyTo");
            files.Add(Measure(f, apply == "" ? LoadWhen.AgentDecides : LoadWhen.Conditional, null, apply == "" ? Phrase.Of("context.note.noApplyTo") : Phrase.Of("context.note.for", ("patterns", apply)))
                with
            { Patterns = apply == "" ? null : Glob.Split(apply) });
        }
        return new ContextReport(Id, "characters", null, null, files, []);
    }
}
