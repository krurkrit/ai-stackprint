// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>Update for a skill the skills tool installed: that tool's own update command, after a copy of the folder and a confirm that shows the command.</summary>
internal static partial class UpdateView
{
    internal static void UpdateToolSkill(Ctx x, Models.Item skill, UpdateItem item) => Fire.Forget(UpdateToolSkillAsync(x, skill, item));

    private static async Task UpdateToolSkillAsync(Ctx x, Models.Item skill, UpdateItem item)
    {
        var tool = await Task.Run(() => SkillsLock.Read().Find(item.Id));   // read again: the command never comes from the saved check
        var why = tool == null ? Phrase.Of("update.skill.notListed") : await Task.Run(() => UpdateManager.CannotUpdate(tool));
        var command = tool == null ? null : UpdateManager.ToolCommand(tool);
        if (tool == null || command == null || why != null)
        {
            await Dialogs.Message(x.Owner, T.Get("update.cannot", ("name", skill.Name)), T.Get(why ?? Phrase.Of("update.skill.badName")), warn: true);
            return;
        }

        var source = tool.Source == "" ? T.Get("update.source.notRecorded") : (tool.OnGitHub ? "github.com/" : "") + tool.Source;
        if (!await Dialogs.Confirm(x.Owner, T.Get("update.skill.toolTitle", ("name", skill.Name)),
                T.Get("update.skill.tool", ("source", source), ("backups", DataFolder.Backups), ("command", UpdateManager.Show(command))), T.Get("update.button")))
        {
            return;
        }

        await RunSkillUpdate(x, skill, tool.Folder, command, "skills update", () => (GitRepo.Short(item.Installed), GitRepo.Short(SkillsLock.Read().Find(tool.Folder)?.Hash)));
    }
}
