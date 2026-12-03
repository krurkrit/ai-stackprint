// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Threading;

namespace AiStackprint.Ui;

/// <summary>
/// Checks again when files change (<see cref="ScanWatcher"/>), instead of on a timer: what the scan reads starts a scan, a project's files start only its
/// checks. Each 2 s after the last change, at most once every 15 s, and only while the window is shown: while it is hidden or minimized a change is only
/// noted, and checked when the window shows again. Projects are not watched on Linux, where a watch per folder of a large tree can use up the system's watches.
/// </summary>
internal partial class MainWindow
{
    private static readonly TimeSpan _watchQuiet = TimeSpan.FromSeconds(2), _watchGap = TimeSpan.FromSeconds(15);

    /// <summary>One kind of check that files start: when it last ran, whether a change waits for it, and the timer until the gap has passed.</summary>
    private sealed class Pending(Action run)
    {
        public ScanWatcher? Watcher;
        public bool Waiting;
        public DateTime Last;
        public DispatcherTimer? Timer;
        public Action Run { get; } = run;
    }

    private Pending? _scanPending, _projectPending;
    private bool _closed;
    private long _perfShown;   // when the dashboard showed the last run's scan (Stopwatch time stamp; 0: there was none)

    private Pending ScanPending => _scanPending ??= new(() => Fire.Forget(ScanAsync(ScanKind.Watch)));

    private Pending ProjectPending => _projectPending ??= new(() =>
    {
        ProjectFiles.Forget();   // the projects' file lists are read anew
        LoadProjectHealth(SettingsStore.Visible(_s.Defs, _s.Settings), [.. _s.Projects.Where(Directory.Exists)]);
    });

    /// <summary>Watches what the scan read and the projects' files; a watcher stays when it would watch the same folders.</summary>
    private void Watch(List<ScanWatcher.Target> targets, List<string> projects)
    {
        Rewatch(ScanPending, targets, false);
        Rewatch(ProjectPending, OperatingSystem.IsLinux() ? [] : [.. projects.Select(p => new ScanWatcher.Target(p, null, true))], true);
    }

    private void Rewatch(Pending p, List<ScanWatcher.Target> targets, bool projects)
    {
        if (_closed || (p.Watcher != null && p.Watcher.Targets.SequenceEqual(targets)))
        {
            return;
        }

        p.Watcher?.Dispose();
        p.Watcher = targets.Count == 0 ? null : new ScanWatcher(targets, () => Dispatcher.UIThread.Post(() => Changed(p)), _watchQuiet, skipBuilds: projects);
    }

    private void StopWatching()
    {
        _closed = true;
        foreach (var p in new[] { _scanPending, _projectPending })
        {
            p?.Timer?.Stop();
            p?.Watcher?.Dispose();
        }
    }

    private bool Hidden => !IsVisible || WindowState == WindowState.Minimized;

    private void Changed(Pending p)
    {
        if (_closed)
        {
            return;
        }

        if (Hidden || _scanning)
        {
            p.Waiting = true;   // nothing runs in the background; a running scan may have read the file before it changed
            return;
        }

        var wait = p.Last + _watchGap - DateTime.UtcNow;
        if (wait > TimeSpan.Zero)
        {
            p.Waiting = true;
            if (p.Timer is not { IsEnabled: true })
            {
                p.Timer = new DispatcherTimer { Interval = wait };
                p.Timer.Tick += (_, _) =>
                {
                    p.Timer?.Stop();
                    Changed(p);
                };
                p.Timer.Start();
            }

            return;
        }

        p.Waiting = false;
        p.Last = DateTime.UtcNow;
        p.Run();
    }

    /// <summary>The window shows again (from the tray or the taskbar): what changed while it was hidden is checked now.</summary>
    private void ShownAgain()
    {
        foreach (var p in new[] { _scanPending, _projectPending })
        {
            if (p is { Waiting: true } && !Hidden)
            {
                Changed(p);
            }
        }
    }

    /// <summary>After every scan: a change seen meanwhile is scanned next.</summary>
    private void Scanned()
    {
        ScanPending.Last = DateTime.UtcNow;
        if (ScanPending.Waiting)
        {
            Changed(ScanPending);
        }
    }

    /// <summary>After the projects' checks: they ran, so the gap counts from now.</summary>
    private void ProjectsChecked() => ProjectPending.Last = DateTime.UtcNow;
}
