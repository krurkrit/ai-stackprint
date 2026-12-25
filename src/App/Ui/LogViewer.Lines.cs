// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Threading;

namespace AiStackprint.Ui;

/// <summary>The session's Lines changed in the viewer's header: <c>+612 −140 · 9 files</c>, and the effort level its models ran at, read with the usage of the log (nothing for a log with no edits).</summary>
internal partial class LogViewer
{
    private void ShowLinesChanged(LogFile? f)
    {
        _changed.Text = "";
        if (f == null || LogParsers.Find(f.Format) == null)
        {
            return;
        }

        Fire.Forget(Task.Run(() => (Edits: UsageStats.EditsOf(f), Efforts: UsageStats.EffortsOf(f)), CancellationToken.None).ContinueWith(t =>
        {
            if (!t.IsCompletedSuccessfully || (t.Result.Edits.Count == 0 && t.Result.Efforts.Count == 0))
            {
                return;
            }

            var total = LinesChanged.Sum(t.Result.Edits);
            string?[] parts = [t.Result.Edits.Count == 0 ? null : $"+{total.Added:N0} −{total.Removed:N0} · {total.Files:N0} files", t.Result.Efforts.Count == 0 ? null : "Effort: " + EffortCard.StepsText(t.Result.Efforts)];
            Dispatcher.UIThread.Post(() =>
            {
                if (_file?.Path == f.Path)
                {
                    _changed.Text = string.Join(" · ", parts.OfType<string>());
                }
            });
        }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default));
    }
}
