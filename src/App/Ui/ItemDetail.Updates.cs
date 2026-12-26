// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>A skill's origin on its page: its git clone or the skills tool that installed it, what is installed, the latest the check found, and your own changes.</summary>
internal partial class ItemDetail
{
    /// <summary>Lines for a skill whose folder is a git clone or that a skills tool installed (label, value); none for any other. Your changes are counted off the UI thread under Busy.</summary>
    private IEnumerable<(string Label, Control Value)> SkillSource()
    {
        if (It.Kind != "Skill" || It.Plugin != null || !Path.GetFileName(It.Path).Equals("SKILL.md", StringComparison.OrdinalIgnoreCase))
        {
            yield break;
        }

        var folder = Path.GetDirectoryName(It.Path)!;
        if (GitRepo.Read(folder) is not { } repo)
        {
            var locked = SkillsLock.Read();
            foreach (var line in locked.Find(folder) is { } tool ? ToolLines(tool, locked.File!) : [])
            {
                yield return line;
            }

            yield break;
        }

        yield return ("Source", Line(GitSkillUpdates.SourceOf(repo)));
        yield return ("Installed", Line(repo.Commit ?? "cannot be read"));
        if (Latest(repo.Folder) is { } latest)
        {
            yield return ("Latest", latest);
        }

        var changes = new ContentControl();
        Busy.Into(changes, "Counting…", _ => GitIndex.Changes(repo), n => Line(n switch
        {
            null => "cannot be told (the git index cannot be read)",
            0 => "none",
            1 => "1 file (Update is off until it is committed or undone)",
            _ => $"{n} files (Update is off until they are committed or undone)"
        }));
        yield return ("Your changes", changes);
    }

    /// <summary>The Update button of a skill with a newer version that has a source of its own (a skill from a plugin follows the plugin).</summary>
    private Button? SkillUpdate()
    {
        if (It.Kind != "Skill" || It.Plugin != null || !x.S.Settings.CheckItemUpdates)
        {
            return null;
        }

        var folder = Path.GetDirectoryName(It.Path)!;
        var u = x.S.Updates.Find("Skill", It.App, folder) ?? (SkillsLock.Read().Find(folder) is { } tool ? x.S.Updates.Find("Skill", It.App, tool.Folder) : null);
        return u is { Available: true } ? UpdateView.SkillButton(x, It, u) : null;
    }

    /// <summary>What the check found, or null while it is off or has not seen this skill.</summary>
    private Control? Latest(string folder)
    {
        if (!x.S.Settings.CheckItemUpdates || x.S.Updates.Find("Skill", It.App, folder) is not { } u)
        {
            return null;
        }

        var when = x.S.Updates.CheckedUtc is { } t ? $" (asked {LimitsView.Ago(t)})" : "";
        return Line(u.Status == UpdateStatus.Unknown ? "Cannot check: " + u.Why : u.Latest + when);
    }

    private IEnumerable<(string Label, Control Value)> ToolLines(ToolSkill tool, string lockFile)
    {
        static string Day(DateTime? utc) => utc is { } t ? t.ToLocalTime().ToString("d MMM yyyy") : "not recorded";
        yield return ("Source", Line(tool.Shown));
        yield return ("Folder there", Line(tool.FolderThere switch { null => "not recorded", "" => "the repository itself", var f => f }));
        yield return ("Installed", Line($"{Day(tool.InstalledUtc)}, updated {Day(tool.UpdatedUtc)}" + (tool.Hash is { } h ? $" ({GitRepo.Short(h)})" : "")));
        if (Latest(tool.Folder) is { } latest)
        {
            yield return ("Latest", latest);
        }

        var changes = new ContentControl();
        Busy.Into(changes, "Comparing…", _ => GitTree.Changes(tool), n => Line(n switch
        {
            null => "cannot be told",
            0 => "none",
            1 => "1 file (Update is off while it is changed)",
            _ => $"{n} files (Update is off while they are changed)"
        }));
        yield return ("Your changes", changes);
        yield return ("Recorded in", Line(lockFile));
    }

    private static Control Line(string text) => Sel(text, TextSize.Description);
}
