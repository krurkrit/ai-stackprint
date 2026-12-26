// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;

using static AiStackprint.Services.ConfigJson;

namespace AiStackprint.Services;

/// <summary>
/// What each agent may do without asking, read-only from the settings files of a scan at every level, plus the hooks that guard tool calls.
/// Formats (by the keys a file has, not by app): <c>permissions</c> (Claude Code, Cursor CLI: allow / ask / deny lists, defaultMode, sandbox),
/// <c>permission</c> (OpenCode: tool → allow / ask / deny, or patterns), <c>tools</c> and the older top-level keys (Gemini CLI, Qwen Code: allowed,
/// exclude, autoAccept, approval mode), <c>agent.always_allow_tool_actions</c> (Zed), and Codex config.toml (approval_policy, sandbox_mode).
/// Gemini, Qwen, OpenCode and Zed are read best effort: their settings change between versions.
/// </summary>
public static partial class Permissions
{
    public const string Warning = "Warning", Information = "Information", None = "None";
    public static readonly string[] Kinds = ["Mode", "Allow", "Ask", "Deny", "Sandbox", "Hook"];
    public static readonly string[] Risks = [Warning, Information, None];

    /// <summary>Events that run before a tool (or a permission prompt) and can block it, in the apps' own spelling, compared without case.</summary>
    private static readonly HashSet<string> _guardEvents = new(["PreToolUse", "PermissionRequest", "BeforeTool", "beforeShellExecution", "beforeMCPExecution", "beforeReadFile", "preToolUse"], StringComparer.OrdinalIgnoreCase);

    /// <summary>Every permission in the scan's settings files, and the guarding hooks among <paramref name="hooks"/>.</summary>
    public static List<Permission> Read(IEnumerable<Item> items, IEnumerable<Hook> hooks)
    {
        var res = new List<Permission>();
        foreach (var g in items.Where(i => i.Kind == "Config" && i.Description == "Settings" && File.Exists(i.Path)).GroupBy(i => i.Path, StringComparer.OrdinalIgnoreCase))
        {
            var first = g.First();
            res.AddRange(InFile(g.Key).Select(p => p with
            {
                Apps = [.. g.Select(i => i.App).Distinct()],
                Level = first.Level,
                LevelLabel = first.LevelLabel,
                Project = first.Project
            }));
        }

        res.AddRange(hooks.Where(h => _guardEvents.Contains(h.Event)).Select(h => new Permission("Hook", $"{h.Name} → {h.What}", h.File)
        {
            Apps = h.Apps,
            Level = h.Level,
            LevelLabel = h.LevelLabel,
            Project = h.Project,
            Note = h.Warn ? h.Note : Phrase.Dots(h.Plugin != null ? Phrase.Of("note.fromPlugin", ("plugin", h.Plugin)) : null, h.Type == "prompt" ? Phrase.Of("permissions.note.hookPrompt") : Phrase.Of("permissions.note.hookRuns")),
            Risk = h.Warn ? Warning : None
        }));
        return res;
    }

    /// <summary>The permissions in one settings file; none when it cannot be read or has none.</summary>
    internal static List<Permission> InFile(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        string text;
        try { text = ContextBudget.ReadText(path); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }

        if (ext == ".toml")
        {
            return Toml(text, path);
        }

        if (ext is not (".json" or ".jsonc"))
        {
            return [];
        }

        try
        {
            using var doc = JsonDocument.Parse(text, Jsonc);
            return doc.RootElement.ValueKind == JsonValueKind.Object ? Json(doc.RootElement, path) : [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>An allow rule that lets any shell command run: Bash, Bash(*), Shell(*), run_shell_command, or a bare *.</summary>
    internal static bool AnyShell(string rule)
    {
        var r = rule.Trim();
        if (r == "*")
        {
            return true;
        }

        var open = r.IndexOf('(');
        var tool = open < 0 ? r : r[..open];
        var arg = open < 0 ? "" : r[(open + 1)..].TrimEnd(')').Trim();
        return tool.Trim() is "Bash" or "Shell" or "run_shell_command" or "ShellTool" or "bash" or "shell" && arg is "" or "*" or ":*" or "**";
    }

    private static Permission Rule(string kind, string rule, string file, Phrase? note = null, string risk = None) =>
        new(kind, Mask(rule), file) { Note = note, Risk = risk };

    private static Permission AllowRule(string rule, string file) =>
        AnyShell(rule) ? Rule("Allow", rule, file, Phrase.Of("permissions.note.anyShell"), Warning) : Rule("Allow", rule, file);
}
