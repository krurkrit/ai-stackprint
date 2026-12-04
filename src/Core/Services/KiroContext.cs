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
        Steering(Path.Combine(home, ".kiro", "steering"), "Global steering");
        Steering(Path.Combine(project, ".kiro", "steering"), "Workspace steering");
        var agents = Path.Combine(project, "AGENTS.md");
        if (File.Exists(agents))
        {
            files.Add(Measure(agents, LoadWhen.Always, null, "AGENTS.md is always included"));
        }

        return new ContextReport(Id, "characters", null, null, files, []);

        void Steering(string dir, string where)
        {
            foreach (var f in FilesIn(dir, "*.md"))
            {
                var doc = SkillDoc.Parse(ReadText(f));
                var pattern = doc.Get("fileMatchPattern");
                var (load, note) = doc.Get("inclusion").ToLowerInvariant() switch
                {
                    "" or "always" => (LoadWhen.Always, where),
                    "filematch" => (LoadWhen.Conditional, $"{where} · for {pattern}"),
                    "manual" => (LoadWhen.Manual, $"{where} · when referenced with #{Path.GetFileNameWithoutExtension(f)}"),
                    "auto" => (LoadWhen.AgentDecides, $"{where} · the agent decides from its description"),
                    var other => (LoadWhen.Manual, $"{where} · unknown inclusion: {other}"),
                };
                files.Add(Measure(f, load, null, note) with { Patterns = load == LoadWhen.Conditional && pattern != "" ? Glob.Split(pattern) : null });
            }
        }
    }
}
