// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

using static AiStackprint.Services.ContextBudget;

namespace AiStackprint.Services;

/// <summary>
/// Codex (developers.openai.com/codex/guides/agents-md): the global AGENTS.override.md or AGENTS.md, then one file per folder from the project root
/// (nearest .git) down to the start folder: AGENTS.override.md, AGENTS.md, then project_doc_fallback_filenames. Empty files are skipped.
/// Project files stop at project_doc_max_bytes (32 KiB by default) without a warning.
/// </summary>
internal partial class CodexContext : IContextRule
{
    public string Id => "codex";
    internal const int DefaultMaxBytes = 32 * 1024;
    private static readonly string[] _agentsFiles = ["AGENTS.override.md", "AGENTS.md"];   // in this order, per folder

    public ContextReport Read(string project, string start, string home)
    {
        var codexHome = Environment.GetEnvironmentVariable("CODEX_HOME") is { Length: > 0 } c ? c : Path.Combine(home, ".codex");
        var config = ReadText(Path.Combine(codexHome, "config.toml"));
        var max = MaxBytesSetting().Match(config) is { Success: true } m && long.TryParse(m.Groups[1].Value, out var n) ? n : DefaultMaxBytes;
        var fallbacks = FallbackSetting().Match(config) is { Success: true } f
            ? Quoted().Matches(f.Groups[1].Value).Select(x => x.Groups[1].Value).ToList() : [];
        var files = new List<ContextFile>();
        var findings = new List<Finding>();

        var global = _agentsFiles.Select(n => Path.Combine(codexHome, n)).FirstOrDefault(p => File.Exists(p) && new FileInfo(p).Length > 0);
        if (global != null)
        {
            files.Add(Measure(global, LoadWhen.Always, null, "Global · not counted in project_doc_max_bytes") with { Counted = false });
        }

        var root = RootOf(start, [".git"]) ?? start;
        long used = 0;
        foreach (var dir in Chain(root, start))
        {
            var pick = _agentsFiles.Concat(fallbacks).Select(n => Path.Combine(dir, n)).FirstOrDefault(p => File.Exists(p) && new FileInfo(p).Length > 0);
            if (pick == null)
            {
                continue;
            }

            var cf = Measure(pick, LoadWhen.Always, null, Path.GetFileName(pick) == "AGENTS.override.md" ? "Override: AGENTS.md here is skipped" : null);
            var left = Math.Max(0, max - used);
            if (cf.Bytes > left)
            {
                cf = cf with
                {
                    Kept = left,
                    Cut = true,
                    Note = left == 0 ? "Not loaded: over project_doc_max_bytes" : $"Cut after {left:N0} bytes"
                };
                findings.Add(new(left == 0 ? $"{Rel(pick, root)} is not loaded: the files before it already use the {max:N0}-byte limit (project_doc_max_bytes)."
                    : $"{Rel(pick, root)} is cut after {left:N0} of {cf.Bytes:N0} bytes: Codex stops at {max:N0} bytes (project_doc_max_bytes) without a warning."));
            }
            used += cf.Kept ?? cf.Bytes;
            files.Add(cf);
        }
        return new ContextReport(Id, "bytes", max, $"project_doc_max_bytes = {max:N0} (config.toml); the global AGENTS.md is not counted.", files, findings);
    }

    private static string Rel(string p, string root) => Path.GetRelativePath(root, p);
    [GeneratedRegex(@"(?m)^\s*project_doc_max_bytes\s*=\s*(\d+)")]
    private static partial Regex MaxBytesSetting();
    [GeneratedRegex(@"(?m)^\s*project_doc_fallback_filenames\s*=\s*\[(.*?)\]")]
    private static partial Regex FallbackSetting();
    [GeneratedRegex("\"([^\"]+)\"")]
    private static partial Regex Quoted();
}
