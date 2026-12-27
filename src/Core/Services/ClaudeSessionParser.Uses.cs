// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;
using System.Text.RegularExpressions;

namespace AiStackprint.Services;

/// <summary>
/// What was used in a Claude Code session: each call of its <c>Skill</c> tool names the skill, of its <c>Agent</c> tool (<c>Task</c> before) the agent, and
/// a server's tool is called <c>mcp__server__tool</c>. A <c>/name</c> the user typed is a message that starts with a <c>&lt;command-…&gt;</c> tag (a skill, a custom
/// command or one of the app's own: which one is found when it is matched to what is on this computer). A hook that ran leaves an attachment (<c>.Hooks</c>).
/// </summary>
internal partial class ClaudeSessionParser
{
    private const string McpTool = "mcp__", DefaultAgent = "general-purpose";

    public IReadOnlySet<string> UseKinds { get; } = new HashSet<string> { ItemUse.Skill, ItemUse.Command, ItemUse.Agent, ItemUse.Server, ItemUse.Hook };

    private static readonly byte[][] _useMarks =
        ["\"Skill\""u8.ToArray(), "\"Agent\""u8.ToArray(), "\"Task\""u8.ToArray(), "\"mcp__"u8.ToArray(), "<command-name>"u8.ToArray(), "\"hookEvent\""u8.ToArray()];

    [GeneratedRegex("<command-name>/?([^<]+)</command-name>")]
    private static partial Regex CommandName();

    public List<ItemUse> Uses(IEnumerable<ReadOnlyMemory<byte>> lines, UseCursor at)
    {
        var uses = new List<ItemUse>();
        var hooks = new HookRuns(at.HooksTo);
        foreach (var e in LogParsers.Json(LogParsers.UntilFound(lines, "\"cwd\""u8.ToArray(), at.Project != "", _useMarks)))
        {
            if (at.Project == "" && e.Str("cwd") is { Length: > 0 } cwd)
            {
                at.Project = ProjectOf(cwd);   // where the session was started; a later line may have the folder of a "cd"
            }

            if (e.Time() is not { } time)
            {
                continue;
            }

            var day = DateOnly.FromDateTime(time);
            var content = e.Get("message").Get("content");
            if (e.Is("type", "attachment"))
            {
                hooks.Add(e, time, at.Project);
            }
            else if (e.Is("type", "assistant") && content.ValueKind == JsonValueKind.Array)
            {
                uses.AddRange(content.EnumerateArray().Where(b => b.Is("type", "tool_use")).Select(b => (Id: b.Str("id"), Used: Called(b)))
                    .Where(c => c.Used != null).Select(c => new ItemUse(day, c.Used!.Value.Kind, c.Used.Value.Name, at.Project, 1, c.Id)));
            }
            else if (e.Is("type", "user") && Typed(content) is { } name)
            {
                uses.Add(new(day, ItemUse.Command, name, at.Project, 1, e.Str("uuid")));
            }
        }

        at.HooksTo = hooks.To;
        uses.AddRange(hooks.Uses);
        return uses;
    }

    /// <summary>What a tool call used, or null: one of the app's own tools.</summary>
    private static (string Kind, string Name)? Called(JsonElement call)
    {
        var tool = call.Str("name");
        if (tool == "Skill")
        {
            return call.Get("input").Str("skill") is { Length: > 0 } skill ? (ItemUse.Skill, skill.TrimStart('/')) : null;
        }

        if (tool is "Agent" or "Task")
        {
            return (ItemUse.Agent, call.Get("input").Str("subagent_type") is { Length: > 0 } agent ? agent : DefaultAgent);
        }

        return tool.StartsWith(McpTool, StringComparison.Ordinal) && LogParsers.ServerTool(tool) is { } name ? (ItemUse.Server, name) : null;
    }

    /// <summary>The name of a <c>/name</c> message, or null: a prompt that only quotes the tag does not start with it.</summary>
    private static string? Typed(JsonElement content)
    {
        var text = content.ValueKind == JsonValueKind.String ? content.GetString()!
            : content.ValueKind == JsonValueKind.Array ? content.EnumerateArray().Where(b => b.Is("type", "text")).Select(b => b.Str("text")).FirstOrDefault() ?? "" : "";
        return text.TrimStart().StartsWith("<command-", StringComparison.Ordinal) && CommandName().Match(text) is { Success: true } m ? m.Groups[1].Value.Trim() : null;
    }

    /// <summary>The project's name; a session in one of Claude Code's own worktrees (<c>project/.claude/worktrees/x</c>) belongs to the project.</summary>
    private static string ProjectOf(string cwd)
    {
        var at = cwd.Replace('\\', '/').IndexOf("/.claude/worktrees/", StringComparison.Ordinal);
        return LogParsers.ProjectName(at > 0 ? cwd[..at] : cwd);
    }
}
