// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The button a Health row has for its <see cref="HealthIssue.Fix"/>. Today only Claude Code's <see cref="CleanupPeriod"/>: "Set to 90 days" reads settings.json again and measures the
/// session logs (a spinner in the button meanwhile), asks in a plain confirm with the exact change, then saves (backup first, refused if the file changed) and drops the row.
/// </summary>
internal partial class HealthView
{
    private Control FixButton(HealthIssue i)
    {
        if (i.Fix != CleanupPeriod.Fix)
        {
            return new Panel();
        }

        Button? b = null;
        b = Btn($"Set to {CleanupPeriod.Target} days", () => Fire.Forget(KeepAsync(i, b!)));
        b.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
        ToolTip.SetTip(b, $"Asks first, then sets {CleanupPeriod.Key} to {CleanupPeriod.Target} in Claude Code's settings.json");
        return b;
    }

    private async Task KeepAsync(HealthIssue i, Button b)
    {
        var label = b.Content;
        b.IsEnabled = false;
        b.Content = Busy.Spinner();
        try
        {
            var defs = x.S.Defs;
            var home = PathUtil.Home;
            var change = await Task.Run(() => CleanupPeriod.Prepare(defs, home));
            b.Content = label;   // measured: the label again while the question is open (the button stays off until it is answered)
            if (change == null)
            {
                Toast.Show("Claude Code's settings changed: there is nothing to set now");
                Drop(i);
                return;
            }

            if (!await Dialogs.Confirm(x.Owner, $"Keep Claude Code's files for {CleanupPeriod.Target} days?", Ask(change, home), "Save"))
            {
                return;
            }

            var backup = CleanupPeriod.Apply(change);
            Toast.Show($"Claude Code keeps its session files for {CleanupPeriod.Target} days · {(backup == null ? "settings.json created" : "backup kept")}");
            Drop(i);
        }
        catch (FileChangedException)
        {
            await Dialogs.Message(x.Owner, "Not saved", $"Claude Code's settings.json changed while the question was open, so nothing was written. Press Set to {CleanupPeriod.Target} days again to read it anew.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or JsonException)
        {
            await Dialogs.Message(x.Owner, "Not saved", e.Message);
        }
        finally
        {
            b.Content = label;
            b.IsEnabled = true;
        }
    }

    /// <summary>The row goes at once (the next scan reads the file again and agrees).</summary>
    internal void Drop(HealthIssue i)
    {
        x.S.Health.Remove(i);
        Fill();
    }

    /// <summary>The confirm's text: the exact change, what it means for Claude Code's files and the size of its session logs now, and the backup.</summary>
    internal static string Ask(CleanupPeriod.Change c, string home)
    {
        var file = ContextBudget.Inside(c.Path, home) ? "~" + Path.DirectorySeparatorChar + Path.GetRelativePath(home, c.Path) : c.Path;
        var (key, target) = (CleanupPeriod.Key, CleanupPeriod.Target);
        var what = c.Text == null ? $"Creates {file} with \"{key}\": {target}."
            : c.From is { } from ? $"Changes {key} from {from} to {target} in {file}."
            : $"Adds \"{key}\": {target} to {file}.";
        var keep = $"Claude Code then keeps its session files and what goes with them (file history, plans, shell snapshots) for {target} days instead of {c.Days}.";
        if (c.SessionBytes > 0)
        {
            var times = (double)target / c.Days;
            var more = times >= 2 ? $"about {Math.Round(times).ToString(CultureInfo.CurrentCulture)} times as much"
                : times >= 1.25 ? $"about {times.ToString("0.#", CultureInfo.CurrentCulture)} times as much" : "a little more";
            keep += $" Its session logs take {LogViewer.Size(c.SessionBytes)} now; {target} days may take {more}.";
        }

        var safe = c.Text == null ? "Nothing else is written." : "The file is copied to the backups folder first, and nothing is written if it changes before you save.";
        return $"{what}\n\n{keep}\n\n{safe}";
    }
}
