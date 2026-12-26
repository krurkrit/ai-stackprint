// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>Update on the Plugins page (and on the rows of the skills a plugin brings).</summary>
internal static partial class UpdateView
{
    /// <summary>Update on the Plugins page: shows the app's own command, asks, runs it (no shell), shows what it said, then scans again.</summary>
    internal static void UpdatePlugin(Ctx x, Models.AppDefinition d, Models.Item plugin, UpdateItem item) => Fire.Forget(UpdatePluginAsync(x, d, plugin, item));

    private static async Task UpdatePluginAsync(Ctx x, Models.AppDefinition d, Models.Item plugin, UpdateItem item)
    {
        List<string>? command;
        try { command = UpdateManager.PluginCommand(d, plugin.Name); }
        catch (ArgumentException e)
        {
            await Dialogs.Message(x.Owner, T.Get("update.plugin.cannot"), e.Message);
            return;
        }

        if (command == null)
        {
            await Dialogs.Message(x.Owner, T.Get("update.plugin.cannot"), T.Get("update.plugin.noCommand", ("app", d.Name)));
            return;
        }

        var skills = x.S.Items.Where(i => i.Kind == "Skill" && i.App == plugin.App && i.Plugin == plugin.Name).Select(i => i.Name).Distinct().Order().ToList();
        var shown = UpdateManager.Show(command);
        var text = skills.Count == 0
            ? T.Get("update.plugin.text", ("old", item.Installed ?? ""), ("new", item.Latest ?? ""), ("app", d.Name), ("command", shown))
            : T.Get("update.plugin.textSkills", ("old", item.Installed ?? ""), ("new", item.Latest ?? ""), ("app", d.Name), ("command", shown), ("skills", string.Join(", ", skills)));
        if (!await Dialogs.Confirm(x.Owner, T.Get("update.title", ("name", plugin.Name)), text, T.Get("update.button")))
        {
            return;
        }

        Toast.Show(T.Get("update.updating", ("name", plugin.Name)), "arrow_sync", 6);
        try
        {
            var (code, output) = await UpdateManager.Run(command);
            if (code == 0)
            {
                AppActions.Note(ChangeKind.PluginUpdate, d, $"{plugin.Name} {item.Installed} → {item.Latest}", command);
            }

            await Dialogs.Message(x.Owner, code == 0 ? T.Get("update.done", ("name", plugin.Name)) : T.Get("update.failedCode", ("name", plugin.Name), ("code", code)), output, mono: true);
        }
        catch (Exception e) when (e is FileNotFoundException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            await Dialogs.Message(x.Owner, T.Get("update.failed", ("name", plugin.Name)), e.Message);
        }

        x.Rescan();   // the installed version changed on disk
        await CheckItems(x, x.S.Updates);
    }
}
