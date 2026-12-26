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
        var why = tool == null ? "The skills tool's lock file no longer lists it." : await Task.Run(() => UpdateManager.CannotUpdate(tool));
        var command = tool == null ? null : UpdateManager.ToolCommand(tool);
        if (tool == null || command == null || why != null)
        {
            await Dialogs.Message(x.Owner, $"Cannot update {skill.Name}", why ?? "Its name is not one AI Stackprint passes to a command.", warn: true);
            return;
        }

        if (!await Dialogs.Confirm(x.Owner, $"Update skill {skill.Name}",
                $"Gets the newest copy from {(tool.OnGitHub ? "github.com/" : "")}{tool.Source} with the tool that installed it. It runs with your rights, with no shell:\n\n{UpdateManager.Show(command)}\n\n" +
                $"The folder is copied to {DataFolder.Backups} first. npx may download the skills tool from npm, and the tool itself contacts GitHub and skills.sh, whose security warnings it only prints. " +
                "A skill can contain scripts: update only from a source you trust.", "Update"))
        {
            return;
        }

        await RunSkillUpdate(x, skill, tool.Folder, command, "skills update", () => (GitRepo.Short(item.Installed), GitRepo.Short(SkillsLock.Read().Find(tool.Folder)?.Hash)));
    }
}
