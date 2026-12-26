// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using static AiStackprint.Services.ContextBudget;

namespace AiStackprint.Services;

/// <summary>
/// Kiro (kiro.dev/docs/steering): steering files in ~/.kiro/steering and .kiro/steering by inclusion: always (the default), fileMatch with
/// fileMatchPattern, manual (#name in chat). AGENTS.md is always included. No size limit is documented.
/// </summary>
internal sealed class KiroContext : IContextRule
{
    public string Id => "kiro";

    public ContextReport Read(string project, string start, string home)
    {
        var files = new List<ContextFile>();
        Steering(Path.Combine(home, ".kiro", "steering"), Phrase.Of("context.note.kiro.global"));
        Steering(Path.Combine(project, ".kiro", "steering"), Phrase.Of("context.note.kiro.workspace"));
        var agents = Path.Combine(project, "AGENTS.md");
        if (File.Exists(agents))
        {
            files.Add(Measure(agents, LoadWhen.Always, null, Phrase.Of("context.note.kiro.agents")));
        }

        return new ContextReport(Id, "characters", null, null, files, []);

        void Steering(string dir, Phrase where)
        {
            foreach (var f in FilesIn(dir, "*.md"))
            {
                var doc = SkillDoc.Parse(ReadText(f));
                var pattern = doc.Get("fileMatchPattern");
                var (load, note) = doc.Get("inclusion").ToLowerInvariant() switch
                {
                    "" or "always" => (LoadWhen.Always, where),
                    "filematch" => (LoadWhen.Conditional, Phrase.Of("context.note.ruleFor", ("rule", where), ("patterns", pattern))),
                    "manual" => (LoadWhen.Manual, Phrase.Of("context.note.kiro.manual", ("rule", where), ("name", Path.GetFileNameWithoutExtension(f)))),
                    "auto" => (LoadWhen.AgentDecides, Phrase.Of("context.note.kiro.auto", ("rule", where))),
                    var other => (LoadWhen.Manual, Phrase.Of("context.note.kiro.unknown", ("rule", where), ("value", other))),
                };
                files.Add(Measure(f, load, null, note) with { Patterns = load == LoadWhen.Conditional && pattern != "" ? Glob.Split(pattern) : null });
            }
        }
    }
}
