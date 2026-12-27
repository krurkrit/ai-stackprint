// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>What a failing hook's row offers beside Last error: Remove… for one in a file of the user's (<see cref="HookRemoval"/>), its plugin's page, or its file.</summary>
internal partial class HealthView
{
    private Button? HookFix(Hook h)
    {
        if (h.Plugin != null)
        {
            return x.S.Items.Find(i => i.Kind == "Plugin" && i.Name == h.Plugin && h.Apps.Contains(i.App)) is { } plugin ? Btn(T.Get("health.hooks.openPlugin"), () => x.Open(plugin)) : null;
        }

        if (!HookRemoval.Offered(h, x.S.Hooks))
        {
            return Btn(T.Get("common.openFile"), () => PathUtil.OpenFile(h.File)).With(b => ToolTip.SetTip(b, HookRemoval.Own(h) ? T.Get("health.hooks.twice.tip") : h.File));
        }

        Button? b = null;
        b = Btn(T.Get("health.hooks.remove"), () => Fire.Forget(RemoveHookAsync(h, b!)));
        return b;
    }

    private async Task RemoveHookAsync(Hook h, Button b)
    {
        b.IsEnabled = false;
        try
        {
            var change = await Task.Run(() => HookRemoval.Prepare(h));
            if (change == null)
            {
                Toast.Show(T.Get("health.hooks.remove.gone"));   // the file changed since the scan: the rescan shows what is there now
                return;
            }

            if (!await Dialogs.RemoveHook(x, h, change))
            {
                return;
            }

            await Task.Run(() => HookRemoval.Apply(change, h, string.Join(", ", h.Apps.Select(x.AppName))));
            Toast.Show(T.Get("health.hooks.remove.done"));
            DropHook(h);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or JsonException)
        {
            await Dialogs.Message(x.Owner, T.Get("health.keep.failed"), T.Error(e));
        }
        finally
        {
            b.IsEnabled = true;
        }
    }

    /// <summary>Its rows go at once (the next scan reads the file again and agrees).</summary>
    private void DropHook(Hook h)
    {
        x.S.Hooks.Remove(h);
        _fromUses.RemoveAll(i => i.Hook == h);
        Fill();
    }
}
