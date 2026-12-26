// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using static AiStackprint.Services.ContextBudget;

namespace AiStackprint.Services;

/// <summary>
/// OpenCode (opencode.ai/docs/rules): ~/.config/opencode/AGENTS.md, else ~/.claude/CLAUDE.md; every folder's AGENTS.md (else CLAUDE.md) from the
/// start folder up, and those in sub-folders on demand; files named by "instructions" in opencode.json (paths and globs; web addresses are reported, not read).
/// OPENCODE_DISABLE_CLAUDE_CODE(_PROMPT) turns the Claude Code files off. No size limit is documented.
/// </summary>
internal sealed class OpenCodeContext : IContextRule
{
    private static readonly JsonDocumentOptions _jsonc = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };
    public string Id => "opencode";

    public ContextReport Read(string project, string start, string home)
    {
        var claude = Environment.GetEnvironmentVariable("OPENCODE_DISABLE_CLAUDE_CODE") is not ("1" or "true");
        var claudePrompt = claude && Environment.GetEnvironmentVariable("OPENCODE_DISABLE_CLAUDE_CODE_PROMPT") is not ("1" or "true");
        var config = Path.Combine(home, ".config", "opencode");
        var files = new List<ContextFile>();
        var findings = new List<Finding>();

        var global = Path.Combine(config, "AGENTS.md");
        if (File.Exists(global))
        {
            files.Add(Measure(global, LoadWhen.Always, null, Phrase.Of("context.note.global")));
        }
        else if (claudePrompt && File.Exists(Path.Combine(home, ".claude", "CLAUDE.md")))
        {
            files.Add(Measure(Path.Combine(home, ".claude", "CLAUDE.md"), LoadWhen.Always, null, Phrase.Of("context.note.opencode.claudeGlobal")));
        }

        // the start folder first, then every folder up: below the home folder ("toward home": we leave home itself out), or up to the project root for a workspace outside it
        var folders = Inside(start, home) ? Chain(home, start).Skip(1) : Chain(RootOf(start, [".git"]) ?? project, start);
        foreach (var dir in folders.Reverse())
        {
            if (Own(dir, claude) is { } own && !files.Any(x => Same(x.Path, own)))
            {
                files.Add(Measure(own, LoadWhen.Always, null, Path.GetFileName(own) == "AGENTS.md" ? Phrase.Of("context.note.opencode.up") : Phrase.Of("context.note.opencode.claude")));
            }
        }

        foreach (var (file, root) in new[] { (Path.Combine(config, "opencode.json"), config), (Path.Combine(config, "opencode.jsonc"), config),
            (Path.Combine(project, "opencode.json"), project), (Path.Combine(project, "opencode.jsonc"), project) })
        {
            Instructions(file, root, files, findings);
        }

        foreach (var dir in Below(start, ["AGENTS.md", "CLAUDE.md"]).Select(f => Path.GetDirectoryName(f)!).Distinct())
        {
            if (Own(dir, claude) is { } own && !files.Any(x => Same(x.Path, own)))
            {
                files.Add(Measure(own, LoadWhen.OnDemand, null, Phrase.Of("context.note.opencode.below")));
            }
        }

        return new ContextReport(Id, "characters", null, null, files, findings);
    }

    /// <summary>A folder's file: AGENTS.md, else CLAUDE.md unless the Claude Code files are turned off.</summary>
    private static string? Own(string dir, bool claude) =>
        File.Exists(Path.Combine(dir, "AGENTS.md")) ? Path.Combine(dir, "AGENTS.md")
        : claude && File.Exists(Path.Combine(dir, "CLAUDE.md")) ? Path.Combine(dir, "CLAUDE.md")
        : null;

    /// <summary>"instructions": paths and globs relative to the config's folder, added at launch; web addresses noted.</summary>
    private static void Instructions(string config, string root, List<ContextFile> files, List<Finding> findings)
    {
        if (!File.Exists(config))
        {
            return;
        }

        List<string> list;
        try
        {
            using var doc = JsonDocument.Parse(ReadText(config), _jsonc);
            list = doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("instructions", out var i) && i.ValueKind == JsonValueKind.Array
                ? [.. i.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!)] : [];
        }
        catch (JsonException) { return; }

        var name = Path.GetFileName(config);
        List<string>? all = null;
        foreach (var entry in list)
        {
            if (SkillDoc.IsExternal(entry))
            {
                findings.Add(new(Phrase.Of("finding.context.opencode.web", ("file", name), ("address", entry)), false));
                continue;
            }
            var rx = Glob.ToRegex(entry);
            var matched = entry.IndexOfAny(['*', '?', '{', '[']) < 0
                ? [entry]
                : (all ??= ProjectFiles.List(root, out _)).Where(r => rx.IsMatch(r)).ToList();
            foreach (var rel in matched)
            {
                var f = Path.GetFullPath(Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar)));
                if (File.Exists(f) && !files.Any(x => Same(x.Path, f)))
                {
                    files.Add(Measure(f, LoadWhen.Always, null, Phrase.Of("context.note.opencode.listed", ("file", name))));
                }
            }

            if (matched.Count == 0 || (matched.Count == 1 && !File.Exists(Path.Combine(root, matched[0]))))
            {
                findings.Add(new(Phrase.Of("finding.context.opencode.noMatch", ("file", name), ("entry", entry))));
            }
        }
    }
}
