// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using static AiStackprint.Services.ContextBudget;

namespace AiStackprint.Services;

/// <summary>
/// Qwen Code (qwenlm.github.io/qwen-code-docs: settings, memory): the context file (QWEN.md, or context.fileName in ~/.qwen/settings.json) in
/// ~/.qwen, then in each folder from the project root (.git) down to the start folder; .qwen/QWEN.local.md (personal); AGENTS.md too.
/// No size limit is documented.
/// </summary>
internal sealed class QwenContext : IContextRule
{
    public string Id => "qwen";

    public ContextReport Read(string project, string start, string home)
    {
        var qwen = Environment.GetEnvironmentVariable("QWEN_HOME") is { Length: > 0 } q ? q : Path.Combine(home, ".qwen");
        var names = GeminiContext.Names(ReadText(Path.Combine(qwen, "settings.json")), "QWEN.md");
        var files = new List<ContextFile>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(string path, Phrase? note = null)
        {
            if (File.Exists(path) && seen.Add(Path.GetFullPath(path)))
            {
                files.Add(Measure(path, LoadWhen.Always, null, note));
            }
        }

        foreach (var n in names)
        {
            Add(Path.Combine(qwen, n), Phrase.Of("context.note.global"));
        }

        foreach (var dir in Chain(RootOf(start, [".git"]) ?? start, start))
        {
            foreach (var n in names)
            {
                Add(Path.Combine(dir, n));
            }
        }

        Add(Path.Combine(project, ".qwen", "QWEN.local.md"), Phrase.Of("context.note.localPersonal"));
        Add(Path.Combine(project, "AGENTS.md"), Phrase.Of("context.note.qwen.agents"));
        return new ContextReport(Id, "characters", null, null, files, []);
    }
}
