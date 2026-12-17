// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Plugins page's Version column and Update button: what the daily check (<see cref="UpdateChecker"/>) found for each plugin.</summary>
internal partial class ItemBrowser
{
    internal const string NotChecked = "Not checked";

    /// <summary>What the check found for a plugin; null while the check is off or has not seen it.</summary>
    private UpdateItem? UpdateOf(Item i) =>
        _kind == "Plugin" && _x.S.Settings.CheckItemUpdates ? _x.S.Updates.Find("Plugin", i.App, MarketplaceUpdates.KeyOf(i.Name, i.Scope, i.Project)) : null;

    /// <summary>The filter value for a plugin: its status, or Not checked.</summary>
    private string UpdateStatusOf(Item i) => UpdateOf(i)?.Status ?? NotChecked;

    /// <summary>The installed version; when a newer one is listed, "2.5.0 → 2.5.1" in the success color; a plugin that cannot be checked says why in a tip.</summary>
    private Control VersionCell(Item i)
    {
        var u = UpdateOf(i);
        if (u is { Available: true })
        {
            return Txt($"{u.Installed} → {u.Latest}", TextSize.Small, false, SuccessKey).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
        }

        return (i.Version is { Length: > 0 } v ? Txt(v, TextSize.Small) : Txt("–", TextSize.Small, false, Muted)).With(t =>   // "–" like every empty value
        {
            if (u is { Status: UpdateStatus.Unknown })
            {
                ToolTip.SetTip(t, "Cannot check: " + u.Why);
            }
        });
    }

    /// <summary>An Update button for a plugin with a newer version, when its app has an update command.</summary>
    private Button? UpdateButton(Item i)
    {
        if (UpdateOf(i) is not { Available: true } u || _x.S.Def(i.App) is not { PluginCommands.Update.Count: > 0 } d)
        {
            return null;
        }

        return Btn("Update", () => UpdateView.UpdatePlugin(_x, d, i, u), false, "arrow_sync");
    }
}
