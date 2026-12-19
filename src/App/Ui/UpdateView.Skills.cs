// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>Update on the Skills page for a skill cloned with git: a fast-forward pull, after a copy of the folder and a confirm that shows the command.</summary>
internal static partial class UpdateView
{
    internal static void UpdateSkill(Ctx x, Models.Item skill, UpdateItem item) => Fire.Forget(UpdateSkillAsync(x, skill, item));

    private static async Task UpdateSkillAsync(Ctx x, Models.Item skill, UpdateItem item)
    {
        var folder = item.Id;
        if (await Task.Run(() => UpdateManager.CannotUpdate(folder)) is { } why)
        {
            await Dialogs.Message(x.Owner, $"Cannot update {skill.Name}", why + " Commit or undo them in the folder first; AI Stackprint does not overwrite your own changes.", warn: true);
            return;
        }

        var command = UpdateManager.GitCommand(folder);
        if (!await Dialogs.Confirm(x.Owner, $"Update {skill.Name}",
                $"Changes {GitRepo.Short(item.Installed)} to {GitRepo.Short(item.Latest)} ({item.Source}). " +
                $"The folder is copied to {DataFolder.Backups} first, then git runs with your rights, with no shell:\n\n{UpdateManager.Show(command)}\n\n" +
                "git refuses the pull when it is not a fast-forward. Apps read the new version at their next session.", "Update"))
        {
            return;
        }

        Toast.Show($"Updating {skill.Name}…", "arrow_sync", 6);
        string title, output;
        var when = DateTime.Now;
        string? change = null;
        var what = "git pull --ff-only did not run";
        try
        {
            change = await Task.Run(() => UpdateManager.Backup(folder, DataFolder.Backups, when));
            var (code, said) = await UpdateManager.Run(command);
            what = code == 0 ? $"git pull --ff-only: {GitRepo.Short(item.Installed)} → {GitRepo.Short(item.Latest)}" : $"git pull --ff-only failed (exit {code})";
            title = code == 0 ? $"{skill.Name} updated" : $"Update of {skill.Name} failed" + (code > 0 ? $" (exit {code})" : "");
            output = said + $"\n\nThe folder as it was: {change}\nSettings › History can put it back.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            (title, output) = ($"Update of {skill.Name} failed", e.Message);
        }
        finally
        {
            if (change != null)
            {
                var (backup, note) = (change, new ChangeNote(x.AppName(skill.App), skill.Name, what));
                await Task.Run(() => UpdateManager.Record(backup, folder, note, command, when));   // whatever git did: History shows what is there now
            }
        }

        x.Rescan();   // the skill's files changed on disk
        await Dialogs.Message(x.Owner, title, output, mono: true);
        await CheckItems(x, x.S.Updates);
    }

    /// <summary>What the consent dialog for <paramref name="host"/> says is asked, and how often.</summary>
    private static string Asked(Ctx x, string host)
    {
        if (host == GitSkillUpdates.ApiHost)
        {
            var repos = GitSkillUpdates.Asked(x.S.Items);
            return $"Once a day, AI Stackprint will ask {host} for the latest commit of the branch each cloned skill follows, one request per repository, without signing in:\n\n" +
                (repos.Count == 0 ? "(no skill here is a clone of a GitHub repository yet)" : string.Join("\n", repos)) +
                "\n\nand the repository of any skill you clone from GitHub later.\n\nEach request names a repository and a branch. Nothing about you or this computer is sent. You can turn it off here at any time.";
        }

        var packages = string.Join(", ", x.S.Defs.Select(d => d.Update?.Npm).OfType<string>().Order());
        return $"Once a day, AI Stackprint will ask {host} for the latest version of these packages, one request each:\n\n{packages}\n\n" +
            "Each request names a package. Nothing about you or this computer is sent. You can turn it off here at any time.";
    }
}
