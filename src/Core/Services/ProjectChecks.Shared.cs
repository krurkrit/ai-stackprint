// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

public static partial class ProjectChecks
{
    /// <summary>Apps that name their instruction file differently: the file, and how it can share AGENTS.md.</summary>
    private static readonly (string File, string App, string How)[] _ownFiles =
    [
        ("CLAUDE.md", "Claude Code", "finding.project.ownFile.claude"),
        ("GEMINI.md", "Gemini CLI", "finding.project.ownFile.gemini"),
        ("QWEN.md", "Qwen Code", "finding.project.ownFile.qwen")
    ];

    /// <summary>Info: an app's own file sits next to AGENTS.md without pointing to it, so the two drift apart; apps that read no file here while others do.</summary>
    private static void Shared(string project, List<(AppDefinition App, ContextReport Report)> context, IReadOnlyList<AppDefinition> defs, List<ProjectIssue> issues)
    {
        var agents = Path.Combine(project, "AGENTS.md");
        if (File.Exists(agents))
        {
            foreach (var (name, app, how) in _ownFiles)
            {
                var own = Path.Combine(project, name);
                if (File.Exists(own) && !ContextBudget.ReadText(own).Contains("AGENTS.md", StringComparison.OrdinalIgnoreCase))
                {
                    issues.Add(new([], own, new(Phrase.Of("finding.project.ownFile", ("file", name), ("app", app), ("how", Phrase.Of(how))), false)));
                }
            }
        }

        var reading = context.Count(c => c.Report.Files.Any(f => ContextBudget.Inside(f.Path, project)));
        if (reading == 0)
        {
            return;
        }

        var idle = context.Where(c => !c.Report.Files.Any(f => ContextBudget.Inside(f.Path, project)))
            .Select(c => (c.App, Files: defs.First(d => d.Id == c.App.Id).Configs.Where(f => f.Kind == "instructions" && f.Level == "Project").Select(f => f.Path).Distinct().Take(2).ToList()))
            .Where(c => c.Files.Count > 0).ToList();
        if (idle.Count > 0)
        {
            issues.Add(new([.. idle.Select(i => i.App.Id)], null, new(Phrase.Of("finding.project.idle", ("apps", Phrase.List(idle.Select(i => Reads(i.App, i.Files)), 4))), false)));
        }
    }

    private static Phrase Reads(AppDefinition app, List<string> files) => files.Count > 1
        ? Phrase.Of("finding.project.reads.two", ("app", app.Name), ("file", files[0]), ("other", files[1]))
        : Phrase.Of("finding.project.reads", ("app", app.Name), ("file", files[0]));
}
