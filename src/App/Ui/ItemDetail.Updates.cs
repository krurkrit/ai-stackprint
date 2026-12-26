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

        yield return (T.Get("column.source"), Line(T.Get(GitSkillUpdates.SourceOf(repo))));
        yield return (T.Get("item.installed"), Line(repo.Commit ?? T.Get("item.installed.unknown")));
        if (Latest(repo.Folder) is { } latest)
        {
            yield return (T.Get("item.latest"), latest);
        }

        var changes = new ContentControl();
        Busy.Into(changes, T.Get("item.counting"), _ => GitIndex.Changes(repo), n => Line(n switch
        {
            null => T.Get("item.changes.unknownGit"),
            0 => T.Get("item.changes.none"),
            { } count => T.Get("item.changes.git", ("count", count))
        }));
        yield return (T.Get("item.changes"), changes);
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

        var latest = u.Latest ?? "";
        return Line(u.Status == UpdateStatus.Unknown ? T.Get("update.cannotCheck.why", ("why", T.Said(u.Why)))
            : x.S.Updates.CheckedUtc is { } t ? T.Get("item.latest.asked", ("version", latest), ("ago", LimitsView.Ago(t))) : latest);
    }

    private IEnumerable<(string Label, Control Value)> ToolLines(ToolSkill tool, string lockFile)
    {
        static string Day(DateTime? utc) => utc is { } t ? T.Date(t.ToLocalTime(), "date.dayMonthYear") : T.Get("item.notRecorded");
        yield return (T.Get("column.source"), Line(T.Get(tool.Shown)));
        yield return (T.Get("item.folderThere"), Line(tool.FolderThere switch { null => T.Get("item.notRecorded"), "" => T.Get("item.folderThere.root"), var f => f }));
        yield return (T.Get("item.installed"), Line(tool.Hash is { } h
            ? T.Get("item.installed.datesHash", ("installed", Day(tool.InstalledUtc)), ("updated", Day(tool.UpdatedUtc)), ("hash", GitRepo.Short(h)))
            : T.Get("item.installed.dates", ("installed", Day(tool.InstalledUtc)), ("updated", Day(tool.UpdatedUtc)))));
        if (Latest(tool.Folder) is { } latest)
        {
            yield return (T.Get("item.latest"), latest);
        }

        var changes = new ContentControl();
        Busy.Into(changes, T.Get("item.comparing"), _ => GitTree.Changes(tool), n => Line(n switch
        {
            null => T.Get("item.changes.unknown"),
            0 => T.Get("item.changes.none"),
            { } count => T.Get("item.changes.tool", ("count", count))
        }));
        yield return (T.Get("item.changes"), changes);
        yield return (T.Get("item.recordedIn"), Line(lockFile));
    }

    private static Control Line(string text) => Sel(text, TextSize.Description);
}
