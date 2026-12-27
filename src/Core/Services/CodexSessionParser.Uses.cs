// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

namespace AiStackprint.Services;

/// <summary>
/// What was used in a Codex session: Codex logs no "skill used", so a call that opens a skill's <c>SKILL.md</c> counts as one use of it (an estimate: looking
/// at the file counts too; a patch of it does not). A server's tool is a call of its own (namespace <c>mcp__server</c>), or is called by name in a script the agent
/// runs (<c>tools.mcp__server__tool(…)</c>): each name counts once per script, however often the script calls it. Its logs do not show agents, prompts or hooks.
/// </summary>
internal partial class CodexSessionParser
{
    public IReadOnlySet<string> UseKinds { get; } = new HashSet<string> { ItemUse.Skill, ItemUse.Server };
    public bool EstimatesUses => true;

    /// <summary>The skill's folder, and the plugin when the path is in the plugin cache (<c>plugins/cache/market/plugin/version/…</c>); a path in JSON has doubled backslashes.</summary>
    [GeneratedRegex(@"(?:plugins[\\/]+cache[\\/]+[^\\/\s]+[\\/]+(?<plugin>[^\\/\s]+)[\\/]+[^""'\s]*?)?(?<skill>[\w.\-]+)[\\/]+SKILL\.md")]
    private static partial Regex SkillPath();

    [GeneratedRegex(@"tools\.(mcp__\w+)\s*\(")]
    private static partial Regex ServerCall();

    public List<ItemUse> Uses(IEnumerable<ReadOnlyMemory<byte>> lines, UseCursor at)
    {
        var uses = new List<ItemUse>();
        foreach (var e in LogParsers.Json(LogParsers.UntilFound(lines, "session_meta"u8.ToArray(), at.Project != "", "SKILL.md"u8.ToArray(), "mcp__"u8.ToArray())))
        {
            var p = e.Get("payload");
            if (e.Is("type", "session_meta"))
            {
                at.Project = p.Str("cwd") is { Length: > 0 } cwd ? LogParsers.ProjectName(cwd) : at.Project;
                continue;
            }

            if (!e.Is("type", "response_item") || !(p.Is("type", "function_call") || p.Is("type", "custom_tool_call")) || e.Time() is not { } time)
            {
                continue;
            }

            var day = DateOnly.FromDateTime(time);
            var project = at.Project == "" ? "(unknown)" : at.Project;
            var input = p.Is("type", "function_call") ? p.Str("arguments") : p.Str("input");
            if (input.Contains("*** Begin Patch", StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var name in SkillPath().Matches(input).Select(m => m.Groups["plugin"] is { Success: true } g ? g.Value + ":" + m.Groups["skill"].Value : m.Groups["skill"].Value).Distinct())
            {
                uses.Add(new(day, ItemUse.Skill, name, project, 1, p.Str("call_id") + "/" + name));
            }

            var full = p.Str("namespace") is { Length: > 0 } space && !p.Str("name").StartsWith(space, StringComparison.Ordinal) ? space + "__" + p.Str("name") : p.Str("name");
            var tools = p.Is("type", "function_call") ? [full] : ServerCall().Matches(input).Select(m => m.Groups[1].Value);
            foreach (var tool in tools.Select(LogParsers.ServerTool).OfType<string>().Distinct())
            {
                uses.Add(new(day, ItemUse.Server, tool, project, 1, p.Str("call_id") + "/" + tool));
            }
        }

        return uses;
    }
}
