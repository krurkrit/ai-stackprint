// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;

using static AiStackprint.Services.ConfigJson;

namespace AiStackprint.Services;

/// <summary>
/// Where Claude Code's and Codex's effort level is set: settings files (code.claude.com/docs/en/settings-reference: <c>effortLevel</c>,
/// <c>modelSettings.&lt;model&gt;.effortLevel</c>; Codex <c>config.toml</c>: <c>model_reasoning_effort</c>), and the <c>effort</c> front matter of Claude's
/// skills, commands and agents. Read-only, and only what is written: a level picked in a session wins over all of it.
/// </summary>
public static class EffortSettings
{
    private const string Variable = "CLAUDE_CODE_EFFORT_LEVEL";
    private static readonly string[] _codexKeys = ["model_reasoning_effort", "plan_mode_reasoning_effort"];

    /// <param name="project">Null: only what is not tied to a project.</param>
    public static List<EffortSetting> Read(IEnumerable<AppDefinition> defs, IEnumerable<Item> items, string? project, string home)
    {
        var found = new List<EffortSetting>();
        var claude = new HashSet<string>();
        foreach (var d in defs.Where(d => d.Context is "claude" or "codex"))
        {
            foreach (var c in d.Configs.Where(c => c.Kind == "settings" && PathUtil.OsMatches(c.Os)))
            {
                if (File(c, project, home) is { } file)
                {
                    found.AddRange(OfFile(d, c.Level, file));
                }
            }

            if (d.Context == "claude")
            {
                claude.Add(d.Id);
            }
            else if (project != null)
            {
                found.AddRange(OfFile(d, "Project", Path.Combine(project, ".codex", "config.toml")).Select(s => s with { Detail = s.Detail + ", when Codex trusts the project" }));
            }
        }

        foreach (var i in items.Where(i => claude.Contains(i.App) && i.Kind is "Skill" or "Command" or "Agent").DistinctBy(i => (i.App, i.Path)))
        {
            if (Text(i.Path) is { } text && Effort.Clean(SkillDoc.Parse(text).Get("effort")) is { } level)
            {
                found.Add(new(i.App, i.Level, $"{i.Kind} {i.Name}", i.Path, "effort in its front matter, while it runs", level));
            }
        }

        return found;
    }

    private static string? File(ConfigFile c, string? project, string home) =>
        Scanner.InProject(c.Level) ? project == null ? null : Path.Combine(project, c.Path.Replace('/', Path.DirectorySeparatorChar))
        : c.Path.StartsWith("~/", StringComparison.Ordinal) ? Path.Combine(home, c.Path[2..].Replace('/', Path.DirectorySeparatorChar)) : PathUtil.Expand(c.Path);

    private static List<EffortSetting> OfFile(AppDefinition d, string level, string file)
    {
        if (Text(file) is not { } text)
        {
            return [];
        }

        if (d.Context == "codex")
        {
            return [.. _codexKeys.Select(k => (Key: k, Value: Effort.Clean(RouteFiles.Toml(text, k) ?? ""))).Where(k => k.Value != null)
                .Select(k => new EffortSetting(d.Id, level, null, file, k.Key, k.Value!))];
        }

        try
        {
            using var doc = JsonDocument.Parse(text, Jsonc);
            return Claude(d.Id, level, file, doc.RootElement);
        }
        catch (JsonException)
        {
            return [];   // Health reports a broken settings file
        }
    }

    private static List<EffortSetting> Claude(string app, string level, string file, JsonElement root)
    {
        var found = new List<EffortSetting>();
        void Add(string detail, JsonElement from, string key)
        {
            if (Effort.Clean(from.Str(key)) is { } value)
            {
                found.Add(new(app, level, null, file, detail, value));
            }
        }

        Add($"env.{Variable}, wins over every other setting", root.Get("env"), Variable);
        if (root.Get("modelSettings") is { ValueKind: JsonValueKind.Object } models)
        {
            foreach (var model in models.EnumerateObject())
            {
                Add($"modelSettings, for {model.Name}", model.Value, "effortLevel");
            }
        }

        Add(level == "User" ? "effortLevel, not used by Opus 5.5 and other newer models at this level" : "effortLevel", root, "effortLevel");
        return found;
    }

    private static string? Text(string file)
    {
        try
        {
            return System.IO.File.Exists(file) ? ContextBudget.ReadText(file) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
