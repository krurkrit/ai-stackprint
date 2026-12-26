// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The daily check of apps, plugins and skills for newer versions (<see cref="UpdateChecker"/>), beside the release and model data checks.</summary>
internal static partial class UpdateView
{
    /// <summary>
    /// Shows the last result at once, and checks again when the switch is on, a source exists and the last check was a day ago.
    /// With the switch off nothing is shown or asked.
    /// </summary>
    private static async Task ItemUpdatesAsync(Ctx x)
    {
        if (!x.S.Settings.CheckItemUpdates)
        {
            x.S.Updates = UpdateReport.Empty;
            return;
        }

        var last = x.S.Updates = await Task.Run(() => UpdateChecker.Load());
        if (UpdateSources.All.Count > 0 && UpdateChecker.Due(last, DateTime.UtcNow))
        {
            await CheckItems(x, last);
        }
    }

    /// <summary>
    /// Runs the allowed sources now (the daily check, or Check now) and keeps the report in the state. On the Dashboard only its Updates card is drawn again: with a
    /// spinner while the check runs, then with the result; any other page is redrawn when it is done. A check already running is not started again.
    /// </summary>
    internal static async Task CheckItems(Ctx x, UpdateReport last)
    {
        if (x.S.CheckingUpdates)
        {
            return;
        }

        var hosts = UpdateSources.Hosts.Where(h => UpdateSources.Allowed(x.S.Settings, h)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var (defs, items) = (x.S.Defs, x.S.Items);
        x.S.CheckingUpdates = true;
        x.RedrawUpdates();
        try
        {
            x.S.Updates = await Task.Run(() => UpdateChecker.RunAsync(hosts, defs, items, last, default));
        }
        finally
        {
            x.S.CheckingUpdates = false;
            if (!x.RedrawUpdates())   // also after an unexpected error: the spinner never stays
            {
                x.Refresh();
            }
        }
    }

    /// <summary>
    /// Settings › Updates, below the release and model data: the daily switch, one switch per host the sources ask (turning one on explains what is asked), when it last ran, what each
    /// source said, and Check now.
    /// </summary>
    internal static Control ItemSettings(Ctx x)
    {
        var st = x.S.Settings;
        var daily = new ToggleSwitch
        {
            IsChecked = st.CheckItemUpdates,
        };
        daily.IsCheckedChanged += (_, _) =>
        {
            st.CheckItemUpdates = daily.IsChecked == true;
            SettingsStore.Save(st);
            Startup(x);
            x.Refresh();
        };
        var hosts = new StackPanel { Spacing = Space.S };
        foreach (var host in UpdateSources.Hosts)
        {
            hosts.Children.Add(HostRow(x, host));
        }

        var report = x.S.Updates;
        var last = report.CheckedUtc is { } t ? $"Last check {LimitsView.Ago(t)} · {ReadableLog.Plural(report.Available, "update")}" : "Not checked yet";
        var lines = new StackPanel { Spacing = Space.XS };
        foreach (var (id, r) in report.Sources.Where(s => !s.Value.Ok))
        {
            lines.Children.Add(Txt($"{id}: {r.Message}", TextSize.Description, false, WarningKey));
        }

        return new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Title("Apps, plugins and skills", TextSize.Body),
                Txt("AI Stackprint asks each source below, once a day, for the latest version of the apps it finds here. Claude Code plugins are checked against the marketplace copy on this computer: no network, and only as new as Claude Code's last marketplace refresh. " +
                    "A skill from a plugin follows its plugin; a skill cloned from GitHub, or installed by a skills tool from there, is compared with its repository on GitHub. " +
                    "It reads installed versions from files and never runs an app to ask. " +
                    "Apps, plugins and skills are never updated by themselves: Update asks first and shows the command.", TextSize.Description, false, Muted),
                TraySettings.Labeled(daily, "Check apps, plugins and skills for newer versions once a day"),
                hosts,
                Row(Btn("Check now", () => CheckNow(x), false, "arrow_sync").With(b => b.IsEnabled = st.CheckItemUpdates && !x.S.CheckingUpdates), Txt(last, TextSize.Description, false, Muted)),
                lines
            }
        };
    }

    private static Control HostRow(Ctx x, string host)
    {
        var st = x.S.Settings;
        var on = new ToggleSwitch { IsChecked = UpdateSources.Allowed(st, host), OnContent = "", OffContent = "" };
        on.IsCheckedChanged += (_, _) => Fire.Forget(AllowHost(x, host, on));
        var used = string.Join("; ", UpdateSources.All.Where(s => s.Host == host).Select(s => s.UsedFor));
        var row = (StackPanel)Row(on, Mono(host), Txt(used, TextSize.Description, false, Muted));
        if (UpdateSources.AsksAgain(st, host))
        {
            row.Children.Add(Txt("asks again", TextSize.Description, false, WarningKey).With(c => ToolTip.SetTip(c, "You allowed this host before it was asked about more. Until you allow it again, it is not asked.")));
        }

        return row;
    }

    /// <summary>Turning a host on explains what is asked first; Cancel puts the switch back. Turning it off drops it at once.</summary>
    private static async Task AllowHost(Ctx x, string host, ToggleSwitch on)
    {
        var st = x.S.Settings;
        var allowed = UpdateSources.Allowed(st, host);
        if (on.IsChecked == true && !allowed)
        {
            var ok = await Dialogs.Confirm(x.Owner, $"Check {host}?", Asked(x, host), "Allow");
            if (!ok)
            {
                on.IsChecked = false;
                return;
            }

            UpdateSources.Allow(st, host, true);
        }
        else if (on.IsChecked != true && allowed)
        {
            UpdateSources.Allow(st, host, false);
        }
        else
        {
            return;
        }

        SettingsStore.Save(st);
        x.Refresh();
    }

    private static void CheckNow(Ctx x) => Fire.Forget(CheckItems(x, x.S.Updates));

    /// <summary>Update icon on the Apps page: shows the command, asks, runs it (no shell), shows what it said, then checks again.</summary>
    internal static void UpdateApp(Ctx x, Models.AppDefinition d, UpdateItem item) => Fire.Forget(UpdateAppAsync(x, d, item));

    private static async Task UpdateAppAsync(Ctx x, Models.AppDefinition d, UpdateItem item)
    {
        if (UpdateManager.Command(d, item) is not { } command)
        {
            await Dialogs.Message(x.Owner, $"Cannot update {d.Name}", $"{d.Name} has no update command here: open the app to update it.");
            return;
        }

        if (!await Dialogs.Confirm(x.Owner, $"Update {d.Name}",
                $"Changes {item.Installed} to {item.Latest}. {d.Name}'s update command runs with your rights, with no shell:\n\n{UpdateManager.Show(command)}\n\nClose running {d.Name} sessions first. AI Stackprint checks again afterwards.", "Update"))
        {
            return;
        }

        Toast.Show($"Updating {d.Name}…", "arrow_sync", 6);
        x.S.UpdatingApps[d.Id] = item.Latest ?? "";
        x.Refresh();   // the Apps page shows the spinner
        int code;
        string output;
        try
        {
            (code, output) = await UpdateManager.Run(command);
        }
        catch (Exception e) when (e is FileNotFoundException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            (code, output) = (-1, e.Message);
        }
        finally
        {
            x.S.UpdatingApps.Remove(d.Id);   // the spinner ends with the command, not with the dialog
        }

        if (code == 0)
        {
            AppActions.Note(ChangeKind.AppUpdate, d, $"{item.Installed} → {item.Latest}", command);
        }

        x.Rescan();   // the installed version changed on disk
        await Dialogs.Message(x.Owner, code == 0 ? $"{d.Name} updated" : $"Update of {d.Name} failed" + (code > 0 ? $" (exit {code})" : ""), output, mono: true);
        await CheckItems(x, x.S.Updates);
    }

    /// <summary>Update on the Plugins page: shows the app's own command, asks, runs it (no shell), shows what it said, then scans again.</summary>
    internal static void UpdatePlugin(Ctx x, Models.AppDefinition d, Models.Item plugin, UpdateItem item) => Fire.Forget(UpdatePluginAsync(x, d, plugin, item));

    private static async Task UpdatePluginAsync(Ctx x, Models.AppDefinition d, Models.Item plugin, UpdateItem item)
    {
        List<string>? command;
        try { command = UpdateManager.PluginCommand(d, plugin.Name); }
        catch (ArgumentException e)
        {
            await Dialogs.Message(x.Owner, "Cannot update plugin", e.Message);
            return;
        }

        if (command == null)
        {
            await Dialogs.Message(x.Owner, "Cannot update plugin", $"{d.Name} has no command to update a plugin.");
            return;
        }

        var skills = x.S.Items.Where(i => i.Kind == "Skill" && i.App == plugin.App && i.Plugin == plugin.Name).Select(i => i.Name).Distinct().Order().ToList();
        var brings = skills.Count == 0 ? "" : $"It also updates the skills it brings: {string.Join(", ", skills)}.\n\n";
        if (!await Dialogs.Confirm(x.Owner, $"Update {plugin.Name}",
                $"Changes {item.Installed} to {item.Latest}. {d.Name}'s own command runs with your rights, with no shell:\n\n{UpdateManager.Show(command)}\n\n{brings}Restart {d.Name} afterwards to use the new version.", "Update"))
        {
            return;
        }

        Toast.Show($"Updating {plugin.Name}…", "arrow_sync", 6);
        try
        {
            var (code, output) = await UpdateManager.Run(command);
            if (code == 0)
            {
                AppActions.Note(ChangeKind.PluginUpdate, d, $"{plugin.Name} {item.Installed} → {item.Latest}", command);
            }

            await Dialogs.Message(x.Owner, code == 0 ? $"{plugin.Name} updated" : $"Update of {plugin.Name} failed (exit {code})", output, mono: true);
        }
        catch (Exception e) when (e is FileNotFoundException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            await Dialogs.Message(x.Owner, $"Update of {plugin.Name} failed", e.Message);
        }

        x.Rescan();   // the installed version changed on disk
        await CheckItems(x, x.S.Updates);
    }
}
