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
            await Dialogs.Message(x.Owner, T.Get("update.cannot", ("name", skill.Name)), T.Get("update.commitFirst", ("why", why)), warn: true);
            return;
        }

        var command = UpdateManager.GitCommand(folder);
        if (!await Dialogs.Confirm(x.Owner, T.Get("update.title", ("name", skill.Name)),
                T.Get("update.skill.git", ("old", GitRepo.Short(item.Installed)), ("new", GitRepo.Short(item.Latest)), ("source", T.Said(item.Source)), ("backups", DataFolder.Backups), ("command", UpdateManager.Show(command))),
                T.Get("update.button")))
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
        Toast.Show(T.Get("update.updating", ("name", skill.Name)), "arrow_sync", 6);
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
            title = same ? T.Get("update.same", ("name", skill.Name)) : code == 0 ? T.Get("update.done", ("name", skill.Name)) : FailedTitle(skill.Name, code);
            output = T.Get("update.output", ("output", said), ("path", change));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            (title, output) = (T.Get("update.failed", ("name", skill.Name)), T.Error(e));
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

    /// <summary>The title when a command failed; a code below 0 says nothing (it was stopped).</summary>
    private static string FailedTitle(string name, int code) => code > 0 ? T.Get("update.failedCode", ("name", name), ("code", code)) : T.Get("update.failed", ("name", name));

    /// <summary>Update for a cloned skill or one a skills tool installed; off, with the reason, while its files have your own changes.</summary>
    internal static Button SkillButton(Ctx x, Models.Item skill, UpdateItem u)
    {
        var tool = u.Via == ToolSkillUpdates.Tool;
        var why = tool
            ? u.Changes switch { null => T.Get("update.off.toolUnknown"), 0 => null, _ => T.Get("update.off.toolChanged") }
            : u.Changes switch { null => T.Get("update.off.gitUnknown"), 0 => null, { } n => T.Get("update.off.gitChanged", ("count", n)) };
        var b = W.Btn(T.Get("update.button"), () =>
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
        ToolTip.SetTip(b, why ?? (tool ? T.Get("update.tip.tool") : T.Get("update.tip.git", ("version", GitRepo.Short(u.Latest)))));
        ToolTip.SetShowOnDisabled(b, true);
        return b;
    }

    private static Task<bool> ConfirmHost(Ctx x, string host) => Dialogs.Confirm(x.Owner, T.Get("update.host.title", ("host", host)), Asked(x, host), T.Get("update.host.allow"));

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
            static string List(IReadOnlyList<string> repos) => repos.Count == 0 ? T.Get("update.host.none") : string.Join("\n", repos);
            return T.Get("update.host.github", ("host", host), ("clones", List(GitSkillUpdates.Asked(x.S.Items))), ("tools", List([.. ToolSkillUpdates.Asked(x.S.Items, SkillsLock.Read()).Select(T.Get)])));
        }

        var packages = string.Join(", ", x.S.Defs.Select(d => d.Update?.Npm).OfType<string>().Order());
        return T.Get("update.host.packages", ("host", host), ("packages", packages));
    }
}
