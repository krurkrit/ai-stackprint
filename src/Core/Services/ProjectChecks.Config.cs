// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;

using static AiStackprint.Services.ConfigJson;

namespace AiStackprint.Services;

/// <summary>
/// The project's config files (JSON): secrets, MCP servers, hooks and permission settings; values that look secret are never shown.
/// Personal files (CLAUDE.local.md, settings.local.json, …) that git does not ignore.
/// </summary>
public static partial class ProjectChecks
{
    private static void Configs(string project, IReadOnlyList<AppDefinition> defs, List<ProjectIssue> issues, List<ProjectProgram> programs)
    {
        var files = defs.SelectMany(d => d.Configs.Where(c => Scanner.InProject(c.Level) && c.Kind is "mcp" or "settings" or "hooks" && PathUtil.OsMatches(c.Os)).Select(c => (App: d, Config: c)))
            .GroupBy(x => x.Config.Path.Replace('\\', '/'), StringComparer.OrdinalIgnoreCase);
        foreach (var g in files)
        {
            var path = Path.Combine(project, g.Key.Replace('/', Path.DirectorySeparatorChar));
            if (g.Any(x => x.Config.Kind == "hooks"))
            {
                // a hook file or a folder of them (.github/hooks, .kiro/hooks), in any of the formats Hooks reads
                foreach (var f in Directory.Exists(path) ? Services.Hooks.Files(path) : File.Exists(path) ? [path] : [])
                {
                    AddHooks(Services.Hooks.InFile(f, project, PathUtil.Home), project, f, [.. g.Select(x => x.App.Id).Distinct()], programs, issues);
                }

                continue;
            }

            if (!File.Exists(path) || !Path.GetExtension(path).StartsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            JsonDocument doc;
            try { doc = JsonDocument.Parse(ContextBudget.ReadText(path), Jsonc); }
            catch (JsonException e)
            {
                issues.Add(new([.. g.Select(x => x.App.Id).Distinct()], path, new(Phrase.Of("finding.project.badJson", ("file", g.Key), ("line", (e.LineNumber ?? 0) + 1)))));
                continue;
            }

            using (doc)
            {
                var apps = g.Select(x => x.App.Id).Distinct().ToList();
                var local = g.Any(x => x.Config.Level == "Local");
                Secrets(doc.RootElement, "", g.Key, path, apps, local, issues);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    programs.AddRange(McpServers.Parse(doc.RootElement, path).Select(s => new ProjectProgram(s.Kind + " server", s.Name, s.What, path, s.Note)));
                    Hooks(doc.RootElement, project, path, apps, programs, issues);
                    Permissions(doc.RootElement, g.Key, path, apps, issues);
                }
            }
        }

        foreach (var p in programs.Where(p => p.Note?.StartsWith(McpServers.NotPinned, StringComparison.Ordinal) == true))
        {
            issues.Add(new([], p.File, new(Phrase.Of("finding.project.notPinned", ("server", p.Name), ("file", Rel(project, p.File))), false)));
        }
    }

    /// <summary>String values that look like keys or tokens, by their name (api_key, token, …) or their shape (sk-…, ghp_…).</summary>
    internal static void Secrets(JsonElement e, string at, string rel, string path, List<string> apps, bool local, List<ProjectIssue> issues)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var p in e.EnumerateObject())
                {
                    if (p.Value.ValueKind == JsonValueKind.String && LooksSecret(p.Name, p.Value.GetString()!))
                    {
                        issues.Add(new(apps, path, new(Phrase.Sentences(Phrase.Of("finding.project.secret", ("file", rel), ("key", at + p.Name)),
                            Phrase.Of(local ? "finding.project.secret.local" : "finding.project.secret.shared")), !local)));
                    }
                    else
                    {
                        Secrets(p.Value, at + p.Name + ".", rel, path, apps, local, issues);
                    }
                }

                break;
            case JsonValueKind.Array:
                var i = 0;
                foreach (var v in e.EnumerateArray())
                {
                    if (v.ValueKind == JsonValueKind.String && TokenShape().IsMatch(v.GetString()!))
                    {
                        issues.Add(new(apps, path, new(Phrase.Of("finding.project.secret", ("file", rel), ("key", $"{at.TrimEnd('.')}[{i}]")), !local)));
                    }
                    else
                    {
                        Secrets(v, $"{at.TrimEnd('.')}[{i}].", rel, path, apps, local, issues);
                    }

                    i++;
                }

                break;
            default:
                break;
        }
    }

    /// <summary>Hooks under a top-level "hooks" object (<see cref="Services.Hooks.Parse"/>), named by their event (and matcher); a missing script is an issue.</summary>
    internal static void Hooks(JsonElement root, string project, string path, List<string> apps, List<ProjectProgram> programs, List<ProjectIssue> issues) =>
        AddHooks(Services.Hooks.Parse(root, path, project, PathUtil.Home), project, path, apps, programs, issues);

    private static void AddHooks(IEnumerable<Hook> hooks, string project, string path, List<string> apps, List<ProjectProgram> programs, List<ProjectIssue> issues)
    {
        foreach (var h in hooks)
        {
            programs.Add(new("Hook", h.Name, h.What, path, h.Type != "command" ? h.Type : null));
            if (h.Missing != null)
            {
                issues.Add(new(apps, path, new(Phrase.Of("finding.project.hookMissing", ("hook", h.Name), ("file", Rel(project, path)), ("script", h.Missing)))));
            }
        }
    }

    /// <summary>Claude Code settings that skip permission prompts.</summary>
    internal static void Permissions(JsonElement root, string rel, string path, List<string> apps, List<ProjectIssue> issues)
    {
        if (!root.TryGetProperty("permissions", out var perm) || perm.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        if (Str(perm, "defaultMode") == "bypassPermissions")
        {
            issues.Add(new(apps, path, new(Phrase.Of("finding.project.bypass", ("file", rel)))));
        }

        foreach (var rule in Strings(perm, "allow").Where(r => r.Replace(" ", "", StringComparison.Ordinal) is "Bash" or "Bash(*)" or "Bash(*:*)" or "Bash(:*)"))
        {
            issues.Add(new(apps, path, new(Phrase.Of("finding.project.anyCommand", ("file", rel), ("rule", rule)))));
        }
    }

    /// <summary>
    /// Personal files the apps read in the project (Local config files, and *.local.* instruction files such as CLAUDE.local.md,
    /// AGENTS.local.md, QWEN.local.md) that git does not ignore, so they would be committed with the project.
    /// </summary>
    private static void Personal(string project, List<(AppDefinition App, ContextReport Report)> context, IReadOnlyList<AppDefinition> defs, string home, List<ProjectIssue> issues)
    {
        if (GitIgnore.RepoOf(project) is not { } repo)
        {
            return;
        }

        var files = context.SelectMany(c => c.Report.Files.Where(f => Path.GetFileName(f.Path).Contains(".local.", StringComparison.OrdinalIgnoreCase)).Select(f => (c.App.Id, f.Path)))
            .Concat(defs.SelectMany(d => d.Configs.Where(c => c.Level == "Local" && PathUtil.OsMatches(c.Os))
                .Select(c => (d.Id, Path: Path.Combine(project, c.Path.Replace('/', Path.DirectorySeparatorChar))))))
            .Where(x => File.Exists(x.Path) && ContextBudget.Inside(x.Path, repo))
            .GroupBy(x => Path.GetFullPath(x.Path), StringComparer.OrdinalIgnoreCase).ToList();
        if (files.Count == 0)
        {
            return;
        }

        var git = new GitIgnore(repo, home);
        foreach (var g in files.Where(g => !git.Ignored(Path.GetRelativePath(repo, g.Key).Replace('\\', '/'))))
        {
            issues.Add(new([.. g.Select(x => x.Id).Distinct()], g.Key,
                new(Phrase.Of("finding.project.personal", ("file", Rel(project, g.Key))))));
        }
    }
}
