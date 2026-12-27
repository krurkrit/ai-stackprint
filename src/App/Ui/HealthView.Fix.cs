// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The button a Health row has for its <see cref="HealthIssue.Fix"/>. Those of the rows from the logs are in <c>.Uses</c>. Claude Code's <see cref="CleanupPeriod"/>: "Set to 90 days" reads settings.json again and measures the
/// session logs (a spinner in the button meanwhile), asks in a plain confirm with the exact change, then saves (backup first, refused if the file changed) and drops the row.
/// </summary>
internal partial class HealthView
{
    private Control FixButton(HealthIssue i)
    {
        if (i.Fix != CleanupPeriod.Fix)
        {
            return UseButton(i) ?? new Panel();
        }

        Button? b = null;
        b = Btn(T.Get("health.keep.set", ("days", CleanupPeriod.Target)), () => Fire.Forget(KeepAsync(i, b!)));
        b.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
        ToolTip.SetTip(b, T.Get("health.keep.set.tip", ("key", CleanupPeriod.Key), ("days", CleanupPeriod.Target)));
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
                Toast.Show(T.Get("health.keep.nothing"));
                Drop(i);
                return;
            }

            if (!await Dialogs.Confirm(x.Owner, T.Get("health.keep.title", ("days", CleanupPeriod.Target)), Ask(change, home), T.Get("health.keep.save")))
            {
                return;
            }

            var backup = CleanupPeriod.Apply(change);
            Toast.Show(backup == null ? T.Get("health.keep.created", ("days", CleanupPeriod.Target)) : T.Get("health.keep.saved", ("days", CleanupPeriod.Target)));
            Drop(i);
        }
        catch (FileChangedException)
        {
            await Dialogs.Message(x.Owner, T.Get("health.keep.failed"), T.Get("health.keep.changedMeanwhile", ("days", CleanupPeriod.Target)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or JsonException)
        {
            await Dialogs.Message(x.Owner, T.Get("health.keep.failed"), T.Error(e));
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
        var what = c.Text == null ? T.Get("health.keep.creates", ("file", file), ("key", key), ("days", target))
            : c.From is { } from ? T.Get("health.keep.changes", ("file", file), ("key", key), ("from", from), ("days", target))
            : T.Get("health.keep.adds", ("file", file), ("key", key), ("days", target));
        var times = (double)target / c.Days;
        var keep = c.SessionBytes <= 0 ? T.Get("health.keep.effect", ("days", target), ("now", c.Days))
            : times >= 1.25 ? T.Get("health.keep.effect.times", ("days", target), ("now", c.Days), ("size", LogViewer.Size(c.SessionBytes)),
                ("times", times >= 2 ? Math.Round(times).ToString(CultureInfo.CurrentCulture) : times.ToString("0.#", CultureInfo.CurrentCulture)))
            : T.Get("health.keep.effect.little", ("days", target), ("now", c.Days), ("size", LogViewer.Size(c.SessionBytes)));
        var safe = c.Text == null ? T.Get("health.keep.nothingElse") : T.Get("health.keep.backup");
        return $"{what}\n\n{keep}\n\n{safe}";
    }
}
