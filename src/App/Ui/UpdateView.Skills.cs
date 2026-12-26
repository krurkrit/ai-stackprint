// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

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

        await RunSkillUpdate(x, skill, folder, command, "git pull --ff-only", () => (GitRepo.Short(item.Installed), GitRepo.Short(item.Latest)));
    }

    /// <summary>Copies the folder to the backups, runs the confirmed command, records the change for History, then scans and checks again.</summary>
    /// <param name="did">The command as History names it.</param>
    /// <param name="versions">The installed id before and after, read once the command is done.</param>
    private static async Task RunSkillUpdate(Ctx x, Models.Item skill, string folder, List<string> command, string did, Func<(string Old, string New)> versions)
    {
        Toast.Show($"Updating {skill.Name}…", "arrow_sync", 6);
        string title, output;
        var when = DateTime.Now;
        string? change = null;
        var what = did + " did not run";
        try
        {
            change = await Task.Run(() => UpdateManager.Backup(folder, DataFolder.Backups, when));
            var (code, said) = await UpdateManager.Run(command);
            var (old, now) = versions();
            var same = code == 0 && old == now;   // the command can end well without doing anything
            what = code != 0 ? $"{did} failed (exit {code})" : same ? $"{did}: not changed" : $"{did}: {old} → {now}";
            title = same ? $"{skill.Name} was not changed" : code == 0 ? $"{skill.Name} updated" : $"Update of {skill.Name} failed" + (code > 0 ? $" (exit {code})" : "");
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
                await Task.Run(() => UpdateManager.Record(backup, folder, note, command, when));   // whatever the command did: History shows what is there now
            }
        }

        x.Rescan();   // the skill's files changed on disk
        await Dialogs.Message(x.Owner, title, output, mono: true);
        await CheckItems(x, x.S.Updates);
    }

    /// <summary>Update for a cloned skill or one a skills tool installed; off, with the reason, while its files have your own changes.</summary>
    internal static Button SkillButton(Ctx x, Models.Item skill, UpdateItem u)
    {
        var tool = u.Via == ToolSkillUpdates.Tool;
        var why = tool
            ? u.Changes switch { null => "Cannot update: your own changes cannot be told apart.", 0 => null, _ => "Cannot update: changed on this computer since it was installed." }
            : u.Changes switch { null => "Cannot update: its git index cannot be read.", 0 => null, 1 => "Cannot update: 1 file has your own changes.", var n => $"Cannot update: {n} files have your own changes." };
        var b = W.Btn("Update", () =>
        {
            if (tool)
            {
                UpdateToolSkill(x, skill, u);
            }
            else
            {
                UpdateSkill(x, skill, u);
            }
        }, false, "arrow_sync");
        b.IsEnabled = why == null;
        ToolTip.SetTip(b, why ?? (tool ? "Update it with the skills tool that installed it" : $"Pull {GitRepo.Short(u.Latest)} into this skill's folder"));
        ToolTip.SetShowOnDisabled(b, true);
        return b;
    }

    private static Task<bool> ConfirmHost(Ctx x, string host) => Dialogs.Confirm(x.Owner, $"Check {host}?", Asked(x, host), "Allow");

    /// <summary>Shows what a host is asked about (the ⓘ on Settings › Network).</summary>
    internal static void ShowAsked(Ctx x, string host) => Fire.Forget(Dialogs.Message(x.Owner, host, Asked(x, host)));

    /// <summary>
    /// Settings › Network: allows a host after its consent dialog and turns the daily check on. While that check was off, hosts allowed before were not asked;
    /// they are dropped, so turning one on never turns on another.
    /// </summary>
    internal static async Task<bool> TurnOnHost(Ctx x, string host)
    {
        if (!await ConfirmHost(x, host))
        {
            return false;
        }

        var st = x.S.Settings;
        if (!st.CheckItemUpdates)
        {
            st.UpdateHosts.Clear();
            st.CheckItemUpdates = true;
        }

        UpdateSources.Allow(st, host, true);
        SettingsStore.Save(st);
        Startup(x);
        return true;
    }

    /// <summary>What the consent dialog for <paramref name="host"/> says is asked, and how often.</summary>
    private static string Asked(Ctx x, string host)
    {
        if (host == GitSkillUpdates.ApiHost)
        {
            static string List(IReadOnlyList<string> repos) => repos.Count == 0 ? "(none here yet)" : string.Join("\n", repos);
            return $"Once a day, AI Stackprint will ask {host}, one request per repository, without signing in.\n\nThe latest commit of the branch each cloned skill follows:\n" + List(GitSkillUpdates.Asked(x.S.Items)) +
                "\n\nThe list of files of each repository a skills tool installed skills from:\n" + List(ToolSkillUpdates.Asked(x.S.Items, SkillsLock.Read())) +
                "\n\nand the repository of any skill you clone or install from GitHub later.\n\nEach request names a repository and a branch. Nothing about you or this computer is sent. You can turn it off here at any time.";
        }

        var packages = string.Join(", ", x.S.Defs.Select(d => d.Update?.Npm).OfType<string>().Order());
        return $"Once a day, AI Stackprint will ask {host} for the latest version of these packages, one request each:\n\n{packages}\n\n" +
            "Each request names a package. Nothing about you or this computer is sent. You can turn it off here at any time.";
    }
}
