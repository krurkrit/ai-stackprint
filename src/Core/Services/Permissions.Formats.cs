// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;
using System.Text.RegularExpressions;

using static AiStackprint.Services.ConfigJson;

namespace AiStackprint.Services;

public static partial class Permissions
{
    private const string Edits = "File edits run without asking.", Everything = "Every tool runs without asking.";

    /// <summary>The permissions in a JSON settings file, by the keys it has.</summary>
    private static List<Permission> Json(JsonElement root, string file)
    {
        var res = new List<Permission>();
        if (Obj(root, "permissions") is { } perms)
        {
            Claude(perms, root, file, res);
        }

        if (root.TryGetProperty("permission", out var oc))
        {
            OpenCode(oc, file, res);
        }

        Gemini(root, file, res);
        if (Obj(root, "agent") is { } agent && agent.TryGetProperty("always_allow_tool_actions", out var always) && always.ValueKind == JsonValueKind.True)
        {
            res.Add(Rule("Mode", "\"always_allow_tool_actions\": true", file, "Tool actions run without asking.", Warning));
        }

        return res;
    }

    /// <summary>Claude Code (and Cursor CLI): permissions.allow / ask / deny, permissions.defaultMode, disableBypassPermissionsMode, and the sandbox block.</summary>
    private static void Claude(JsonElement perms, JsonElement root, string file, List<Permission> res)
    {
        if (Str(perms, "defaultMode") is { } mode)
        {
            res.Add(mode switch
            {
                "bypassPermissions" => Rule("Mode", $"\"defaultMode\": \"{mode}\"", file, Everything, Warning),
                "acceptEdits" => Rule("Mode", $"\"defaultMode\": \"{mode}\"", file, Edits, Information),
                "plan" => Rule("Mode", $"\"defaultMode\": \"{mode}\"", file, "Plans first: nothing changes until you approve."),
                _ => Rule("Mode", $"\"defaultMode\": \"{mode}\"", file)
            });
        }

        if (Str(perms, "disableBypassPermissionsMode") == "disable")
        {
            res.Add(Rule("Mode", "\"disableBypassPermissionsMode\": \"disable\"", file, "Bypass mode cannot be turned on."));
        }

        res.AddRange(Strings(perms, "allow").Select(r => AllowRule(r, file)));
        res.AddRange(Strings(perms, "ask").Select(r => Rule("Ask", r, file)));
        res.AddRange(Strings(perms, "deny").Select(r => Rule("Deny", r, file)));
        if (Obj(root, "sandbox") is { } sandbox)
        {
            if (sandbox.TryGetProperty("enabled", out var on) && on.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                res.Add(Rule("Sandbox", $"\"sandbox.enabled\": {(on.GetBoolean() ? "true" : "false")}", file, on.GetBoolean() ? "Shell commands run in a sandbox." : "Shell commands run without a sandbox."));
            }

            if (sandbox.TryGetProperty("autoAllowBashIfSandboxed", out var auto) && auto.ValueKind == JsonValueKind.True)
            {
                res.Add(Rule("Sandbox", "\"sandbox.autoAllowBashIfSandboxed\": true", file, "Sandboxed shell commands run without asking.", Information));
            }
        }
    }

    /// <summary>OpenCode: "permission": "allow" for every tool, or tool → "allow" | "ask" | "deny", or tool → { pattern → action }.</summary>
    private static void OpenCode(JsonElement perm, string file, List<Permission> res)
    {
        void Add(string tool, string? pattern, string action)
        {
            var kind = action switch { "allow" => "Allow", "ask" => "Ask", "deny" => "Deny", _ => null };
            if (kind == null)
            {
                return;
            }

            var rule = pattern == null ? $"{tool}: {action}" : $"{tool} \"{pattern}\": {action}";
            var any = tool == "*" || (tool == "bash" && pattern is null or "*");
            res.Add(kind == "Allow" && any ? Rule(kind, rule, file, tool == "*" ? Everything : "Any shell command runs without asking.", Warning)
                : kind == "Allow" && tool == "edit" ? Rule(kind, rule, file, Edits, Information)
                : Rule(kind, rule, file));
        }

        if (perm.ValueKind == JsonValueKind.String)
        {
            Add("*", null, perm.GetString()!);
            return;
        }

        if (perm.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        foreach (var tool in perm.EnumerateObject())
        {
            if (tool.Value.ValueKind == JsonValueKind.String)
            {
                Add(tool.Name, null, tool.Value.GetString()!);
            }
            else if (tool.Value.ValueKind == JsonValueKind.Object)
            {
                foreach (var p in tool.Value.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.String))
                {
                    Add(tool.Name, p.Name, p.Value.GetString()!);
                }
            }
        }
    }

    /// <summary>Gemini CLI and Qwen Code: tools.allowed / exclude / autoAccept / approvalMode, general.defaultApprovalMode, security.disableYoloMode, and the older top-level keys.</summary>
    private static void Gemini(JsonElement root, string file, List<Permission> res)
    {
        var tools = Obj(root, "tools");
        foreach (var (e, key) in new[] { (tools, "allowed"), (tools, "allowedTools"), ((JsonElement?)root, "allowedTools") })
        {
            if (e is { } el)
            {
                res.AddRange(Strings(el, key).Select(r => AllowRule(r, file)));
            }
        }

        foreach (var (e, key) in new[] { (tools, "exclude"), ((JsonElement?)root, "excludeTools") })
        {
            if (e is { } el)
            {
                res.AddRange(Strings(el, key).Select(r => Rule("Deny", r, file)));
            }
        }

        foreach (var e in new[] { tools, root })
        {
            if (e is { } el && el.TryGetProperty("autoAccept", out var auto) && auto.ValueKind == JsonValueKind.True)
            {
                res.Add(Rule("Mode", "\"autoAccept\": true", file, "Tool calls it considers safe run without asking.", Information));
            }
        }

        foreach (var (e, key) in new[] { (tools, "approvalMode"), (Obj(root, "general"), "defaultApprovalMode"), ((JsonElement?)root, "approvalMode") })
        {
            if (e is { } el && Str(el, key) is { } mode)
            {
                var m = mode.Replace("-", "_", StringComparison.Ordinal).ToLowerInvariant();
                res.Add(m == "yolo" ? Rule("Mode", $"\"{key}\": \"{mode}\"", file, Everything, Warning)
                    : m is "auto_edit" or "autoedit" ? Rule("Mode", $"\"{key}\": \"{mode}\"", file, Edits, Information)
                    : Rule("Mode", $"\"{key}\": \"{mode}\"", file));
            }
        }

        if (Obj(root, "security") is { } sec && sec.TryGetProperty("disableYoloMode", out var noYolo) && noYolo.ValueKind == JsonValueKind.True)
        {
            res.Add(Rule("Mode", "\"disableYoloMode\": true", file, "YOLO mode cannot be turned on."));
        }
    }

    /// <summary>Codex config.toml: approval_policy and sandbox_mode at the top or in a [profiles.*] table, and network access of the workspace-write sandbox.</summary>
    private static List<Permission> Toml(string text, string file)
    {
        var res = new List<Permission>();
        var table = "";
        foreach (var raw in text.Replace("\r", "", StringComparison.Ordinal).Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith('['))
            {
                table = line.Trim('[', ']', ' ');
                continue;
            }

            if (TomlLine().Match(line) is not { Success: true } m)
            {
                continue;
            }

            var key = m.Groups[1].Value;
            var value = m.Groups[3].Success ? m.Groups[3].Value : m.Groups[4].Success ? m.Groups[4].Value : m.Groups[2].Value;
            var where = table == "" ? "" : $"[{table}] ";
            if (table == "" || table.StartsWith("profiles.", StringComparison.Ordinal))
            {
                if (key == "approval_policy")
                {
                    res.Add(value switch
                    {
                        "never" => Rule("Mode", where + line, file, "Never asks: commands run without approval.", Warning),
                        "on-failure" => Rule("Mode", where + line, file, "Asks only when a sandboxed command fails.", Information),
                        "on-request" => Rule("Mode", where + line, file, "Asks before commands outside the sandbox."),
                        "untrusted" => Rule("Mode", where + line, file, "Asks before commands not known to be safe."),
                        _ => Rule("Mode", where + line, file)
                    });
                }
                else if (key == "sandbox_mode")
                {
                    res.Add(value switch
                    {
                        "danger-full-access" => Rule("Sandbox", where + line, file, "No sandbox: commands can change any file and use the network.", Warning),
                        "workspace-write" => Rule("Sandbox", where + line, file, "Writes only inside the working folder."),
                        "read-only" => Rule("Sandbox", where + line, file, "Reads only; changes need approval."),
                        _ => Rule("Sandbox", where + line, file)
                    });
                }
            }
            else if (table == "sandbox_workspace_write" && key == "network_access" && value == "true")
            {
                res.Add(Rule("Sandbox", where + line, file, "Sandboxed commands may use the network.", Information));
            }
        }

        return res;
    }

    private static JsonElement? Obj(JsonElement e, string key) => e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Object ? v : null;

    /// <summary>key = "text" | 'text' | true | false, with an optional comment after it.</summary>
    [GeneratedRegex("""^([A-Za-z_]+)\s*=\s*(?:"([^"]*)"|'([^']*)'|(true|false))\s*(?:#.*)?$""")]
    private static partial Regex TomlLine();
}
