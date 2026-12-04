// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using static AiStackprint.Services.ContextBudget;

namespace AiStackprint.Services;

/// <summary>
/// OpenCode (opencode.ai/docs/rules): ~/.config/opencode/AGENTS.md, else ~/.claude/CLAUDE.md; the first AGENTS.md (else CLAUDE.md) found going up
/// from the start folder; files named by "instructions" in opencode.json (paths and globs; web addresses are reported, not read).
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
            files.Add(Measure(global, LoadWhen.Always, null, "Global"));
        }
        else if (claudePrompt && File.Exists(Path.Combine(home, ".claude", "CLAUDE.md")))
        {
            files.Add(Measure(Path.Combine(home, ".claude", "CLAUDE.md"), LoadWhen.Always, null, "Global · Claude Code's file (no opencode AGENTS.md)"));
        }

        foreach (var dir in Ancestors(start).AsEnumerable().Reverse())
        {
            var agents = Path.Combine(dir, "AGENTS.md");
            var claudeMd = Path.Combine(dir, "CLAUDE.md");
            if (File.Exists(agents))
            {
                files.Add(Measure(agents, LoadWhen.Always, null, "First AGENTS.md going up"));
                break;
            }
            if (claude && File.Exists(claudeMd))
            {
                files.Add(Measure(claudeMd, LoadWhen.Always, null, "Claude Code's file (no AGENTS.md)"));
                break;
            }
        }

        foreach (var (file, root) in new[] { (Path.Combine(config, "opencode.json"), config), (Path.Combine(config, "opencode.jsonc"), config),
            (Path.Combine(project, "opencode.json"), project), (Path.Combine(project, "opencode.jsonc"), project) })
        {
            Instructions(file, root, files, findings);
        }

        return new ContextReport(Id, "characters", null, null, files, findings);
    }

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
                findings.Add(new($"{name} also loads {entry} from the web at launch (not measured here).", false));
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
                    files.Add(Measure(f, LoadWhen.Always, null, $"instructions in {name}"));
                }
            }

            if (matched.Count == 0 || (matched.Count == 1 && !File.Exists(Path.Combine(root, matched[0]))))
            {
                findings.Add(new($"{name} lists \"{entry}\" in instructions, but no file matches it."));
            }
        }
    }
}
