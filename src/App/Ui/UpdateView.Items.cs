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

    /// <summary>Runs the allowed sources now (the daily check, or Check now), keeps the report in the state and redraws the page.</summary>
    internal static async Task CheckItems(Ctx x, UpdateReport last)
    {
        var hosts = x.S.Settings.UpdateHosts.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var (defs, items) = (x.S.Defs, x.S.Items);
        x.S.Updates = await Task.Run(() => UpdateChecker.RunAsync(hosts, defs, items, last, default));
        x.Refresh();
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
            OnContent = "Check apps and plugins for newer versions once a day",
            OffContent = "Check apps and plugins for newer versions once a day"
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
            lines.Children.Add(Txt($"{id}: {r.Message}", TextSize.Caption, false, WarningKey));
        }

        return new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Title("Apps and plugins", TextSize.Body),
                Txt("AI Stackprint asks each source below, once a day, for the latest version of the apps it finds here. Claude Code plugins are checked against the marketplace copy on this computer: no network, and only as new as Claude Code's last marketplace refresh. " +
                    "It reads installed versions from files and never runs an app to ask. " +
                    "Apps, plugins and skills are never updated by themselves: Update on the Apps page asks first and shows the command.", TextSize.Small, false, Muted),
                daily,
                hosts,
                Row(Btn("Check now", () => CheckNow(x), false, "arrow_sync").With(b => b.IsEnabled = st.CheckItemUpdates), Txt(last, TextSize.Small, false, Muted)),
                lines
            }
        };
    }

    private static Control HostRow(Ctx x, string host)
    {
        var st = x.S.Settings;
        var on = new ToggleSwitch { IsChecked = st.UpdateHosts.Contains(host, StringComparer.OrdinalIgnoreCase), OnContent = "", OffContent = "" };
        on.IsCheckedChanged += (_, _) => Fire.Forget(AllowHost(x, host, on));
        var used = string.Join(", ", UpdateSources.All.Where(s => s.Host == host).Select(s => s.UsedFor));
        return Row(on, Mono(host, TextSize.Small), Txt(used, TextSize.Small, false, Muted));
    }

    /// <summary>Turning a host on explains what is asked first; Cancel puts the switch back. Turning it off drops it at once.</summary>
    private static async Task AllowHost(Ctx x, string host, ToggleSwitch on)
    {
        var st = x.S.Settings;
        var allowed = st.UpdateHosts.Contains(host, StringComparer.OrdinalIgnoreCase);
        if (on.IsChecked == true && !allowed)
        {
            var packages = string.Join(", ", x.S.Defs.Select(d => d.Update?.Npm).OfType<string>().Order());
            var ok = await Dialogs.Confirm(x.Owner, $"Check {host}?",
                $"Once a day, AI Stackprint will ask {host} for the latest version of these packages, one request each:\n\n{packages}\n\n" +
                "Each request names a package. Nothing about you or this computer is sent. You can turn it off here at any time.", "Allow");
            if (!ok)
            {
                on.IsChecked = false;
                return;
            }

            st.UpdateHosts.Add(host);
        }
        else if (on.IsChecked != true && allowed)
        {
            st.UpdateHosts.RemoveAll(h => string.Equals(h, host, StringComparison.OrdinalIgnoreCase));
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

        if (!await Dialogs.Confirm(x.Owner, $"Update {plugin.Name}",
                $"Changes {item.Installed} to {item.Latest}. {d.Name}'s own command runs with your rights, with no shell:\n\n{UpdateManager.Show(command)}\n\nRestart {d.Name} afterwards to use the new version.", "Update"))
        {
            return;
        }

        Toast.Show($"Updating {plugin.Name}…", "arrow_sync", 6);
        try
        {
            var (code, output) = await UpdateManager.Run(command);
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
