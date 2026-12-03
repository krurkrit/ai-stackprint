// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Threading;

namespace AiStackprint.Ui;

/// <summary>
/// Scans again when files the scan reads change (<see cref="ScanWatcher"/>), instead of on a timer: 2 s after the last change, at most once every 15 s,
/// and only while the window is shown. While it is hidden or minimized a change is only noted; the scan runs when the window shows again.
/// </summary>
internal partial class MainWindow
{
    private static readonly TimeSpan _watchQuiet = TimeSpan.FromSeconds(2), _watchGap = TimeSpan.FromSeconds(15);

    private ScanWatcher? _watcher;
    private bool _watchPending;          // files changed while the window was hidden or a scan ran
    private DateTime _lastScan;          // when the last scan ended (UTC)
    private DispatcherTimer? _watchWait; // until the gap after the last scan has passed
    private long _perfShown;             // when the dashboard showed the last run's scan (Stopwatch time stamp; 0: there was none)

    /// <summary>Watches what the scan read; the watcher stays when the apps and projects ask for the same folders.</summary>
    private void Watch(List<ScanWatcher.Target> targets)
    {
        if (_closed || (_watcher != null && _watcher.Targets.SequenceEqual(targets)))
        {
            return;
        }

        _watcher?.Dispose();
        _watcher = new ScanWatcher(targets, () => Dispatcher.UIThread.Post(FilesChanged), _watchQuiet);
    }

    private bool _closed;

    private void StopWatching()
    {
        _closed = true;
        _watchWait?.Stop();
        _watcher?.Dispose();
        _watcher = null;
    }

    private bool Hidden => !IsVisible || WindowState == WindowState.Minimized;

    private void FilesChanged()
    {
        if (_closed)
        {
            return;
        }

        if (Hidden || _scanning)
        {
            _watchPending = true;   // nothing runs in the background; a running scan may have read the file before it changed
            return;
        }

        var wait = _lastScan + _watchGap - DateTime.UtcNow;
        if (wait > TimeSpan.Zero)
        {
            _watchPending = true;
            if (_watchWait is not { IsEnabled: true })
            {
                _watchWait = new DispatcherTimer { Interval = wait };
                _watchWait.Tick += (_, _) =>
                {
                    _watchWait?.Stop();
                    FilesChanged();
                };
                _watchWait.Start();
            }

            return;
        }

        _watchPending = false;
        Fire.Forget(ScanAsync(ScanKind.Watch));
    }

    /// <summary>The window shows again (from the tray or the taskbar): the files that changed while it was hidden are scanned now.</summary>
    private void ShownAgain()
    {
        if (_watchPending && !Hidden)
        {
            FilesChanged();
        }
    }

    /// <summary>After every scan: a change seen meanwhile is scanned next.</summary>
    private void Scanned()
    {
        _lastScan = DateTime.UtcNow;
        if (_watchPending)
        {
            FilesChanged();
        }
    }
}
