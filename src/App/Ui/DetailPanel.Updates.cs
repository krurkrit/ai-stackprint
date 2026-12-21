// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>A skill's origin in the detail panel: its git clone, the commit it is at, the latest the check found, and your own changes.</summary>
internal partial class DetailPanel
{
    /// <summary>Lines for a skill whose folder is a git clone (label, value); none for any other. Your changes are counted off the UI thread under Busy.</summary>
    private IEnumerable<(string Label, Control Value)> SkillSource()
    {
        if (It.Kind != "Skill" || It.Plugin != null || !Path.GetFileName(It.Path).Equals("SKILL.md", StringComparison.OrdinalIgnoreCase)
            || GitRepo.Read(Path.GetDirectoryName(It.Path)!) is not { } repo)
        {
            yield break;
        }

        yield return ("Source", Line(GitSkillUpdates.SourceOf(repo)));
        yield return ("Installed", Line(repo.Commit ?? "cannot be read"));
        if (x.S.Settings.CheckItemUpdates && x.S.Updates.Find("Skill", It.App, repo.Folder) is { } u)
        {
            var when = x.S.Updates.CheckedUtc is { } t ? $" (asked {LimitsView.Ago(t)})" : "";
            yield return ("Latest", Line(u.Status == UpdateStatus.Unknown ? "Cannot check: " + u.Why : u.Latest + when));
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

    private static Control Line(string text) => Sel(text, TextSize.Description);
}
