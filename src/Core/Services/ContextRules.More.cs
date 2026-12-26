// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

using static AiStackprint.Services.ContextBudget;

namespace AiStackprint.Services;

/// <summary>
/// Gemini CLI (geminicli.com/docs/cli/gemini-md): ~/.gemini/GEMINI.md, then the context files from the project root down to the start folder,
/// @imports; files in sub-folders when a tool reads there. File names from settings.json context.fileName. No size limit is documented.
/// </summary>
internal partial class GeminiContext : IContextRule
{
    public string Id => "gemini";

    public ContextReport Read(string project, string start, string home)
    {
        var gemini = Path.Combine(home, ".gemini");
        var names = Names(ReadText(Path.Combine(gemini, "settings.json")));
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
            AddImports(path, home, project, 5, files, findings, seen);
        }
        foreach (var n in names)
        {
            Add(Path.Combine(gemini, n), LoadWhen.Always, Phrase.Of("context.note.global"));
        }

        foreach (var dir in Chain(RootOf(start, [".git"]) ?? start, start))
        {
            foreach (var n in names)
            {
                Add(Path.Combine(dir, n), LoadWhen.Always);
            }
        }

        foreach (var f in Below(start, names))
        {
            Add(f, LoadWhen.OnDemand, Phrase.Of("context.note.toolReads"));
        }

        return new ContextReport(Id, "characters", null, null, files, findings);
    }

    /// <summary>context.fileName: a string or a list; <paramref name="fallback"/> when not set.</summary>
    internal static List<string> Names(string settings, string fallback = "GEMINI.md")
    {
        var m = FileNameSetting().Match(settings);
        var list = m.Success ? Quoted().Matches(m.Groups[1].Value).Select(x => x.Groups[1].Value).ToList() : [];
        return list.Count > 0 ? list : [fallback];
    }

    [GeneratedRegex("\"fileName\"\\s*:\\s*(\\[[^\\]]*\\]|\"[^\"]*\")")]
    private static partial Regex FileNameSetting();
    [GeneratedRegex("\"([^\"]+)\"")]
    private static partial Regex Quoted();
}
