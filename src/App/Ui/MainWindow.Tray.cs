// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>
/// With the tray on (Settings › Tray), × hides the window instead of quitting: the page lets go of its controls and memory is given back,
/// while the tray, limit checks, widget and alerts go on. Opening it again shows the page it was left on.
/// </summary>
internal partial class MainWindow
{
    /// <summary>True while the window is hidden in the tray.</summary>
    public bool InTray { get; private set; }

    private void Tray()
    {
        Closing += (_, e) =>
        {
            SavePlace();
            _settings.Save();   // texts typed a moment ago
            if (_host is { } h && e.CloseReason == WindowCloseReason.WindowClosing && !e.IsProgrammatic && h.KeepsRunning)
            {
                e.Cancel = true;
                ToTray();
                h.WentToTray();
            }
        };
        Closed += (_, _) => _host?.MainClosed();
    }

    /// <summary>
    /// Our title bar's ×: what the system's × does. With the tray on it hides the window to the tray; else it closes. A plain <see cref="Window.Close()"/>
    /// is "programmatic" and quits (Quit and scripts use it), so the button must not call it directly.
    /// </summary>
    internal void CloseByUser()
    {
        if (_host is { KeepsRunning: true } h)
        {
            ToTray();
            h.WentToTray();
            return;
        }

        Close();
    }

    /// <summary>Hides the window and drops its page (built again on <see cref="FromTray"/>).</summary>
    public void ToTray()
    {
        InTray = true;
        _palette.Close();
        if (_scanned)
        {
            Leave(_shownView);
            if (_wasLogs)
            {
                _logs.Release();
                _wasLogs = false;
            }

            _shownView = "";
            _x.Escape = null;
            _body.Content = null;
        }

        SavePlace();
        Hide();
        MemoryTrim.Request(workingSet: true);
    }

    /// <summary>Shows the window again on the page it was left on, or on <paramref name="view"/>.</summary>
    public void FromTray(string? view)
    {
        var hidden = InTray;
        InTray = false;
        Show();
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
        if (view != null && _scanned)
        {
            Go(view);
        }
        else if (view != null)
        {
            _view = view;   // the first scan shows it when done
        }
        else if (hidden)
        {
            Refresh();
        }
    }
}
