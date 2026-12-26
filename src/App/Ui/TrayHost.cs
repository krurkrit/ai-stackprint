// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>
/// The tray icon while "Keep running in the tray" is on: the ring of the most-used limit (the app icon with no reading), one line per app in the tooltip,
/// and the menu (narrow: no usage line, the tooltip has it): Open AI Stackprint, Show widget, Pause alerts for 1 hour, Settings, Quit. A left click opens the window (on macOS the menu opens, as is the convention there).
/// </summary>
internal sealed class TrayHost : IDisposable
{
    private readonly AppHost _h;
    private readonly TrayIcon _icon;
    private (int Percent, bool Dark, uint Accent)? _drawn;

    public TrayHost(AppHost h)
    {
        _h = h;
        _icon = new TrayIcon { Icon = TrayIconArt.App(), ToolTipText = "AI Stackprint", IsVisible = true };
        _icon.Clicked += (_, _) =>
        {
            if (!OperatingSystem.IsMacOS())
            {
                h.Open(null);
            }
        };
        TrayIcon.SetIcons(Application.Current!, [_icon]);
        Application.Current!.ActualThemeVariantChanged += ThemeChanged;   // the menu's icons are drawn in the theme's muted color
        Update();
    }

    private void ThemeChanged(object? sender, EventArgs e) => Update();

    /// <summary>The ring, the tooltip and the menu from the latest readings; the ring is drawn again only when the percent, the taskbar theme or the accent changed.</summary>
    public void Update()
    {
        var apps = _h.WidgetApps(forTray: true);
        var top = WidgetRows.MostUsed(apps);
        var dark = TrayIconArt.TaskbarDark();
        if (top is { } t)
        {
            var key = ((int)Math.Round(t.Used), dark, TrayIconArt.Color(W.Accent, dark).ToUInt32());
            if (_drawn != key)
            {
                _drawn = key;
                _icon.Icon = TrayIconArt.Ring(t.Used, dark);
            }
        }
        else if (_drawn != null)
        {
            _drawn = null;
            _icon.Icon = TrayIconArt.App();
        }

        _icon.ToolTipText = WidgetRows.Tooltip(apps, T.Get);
        var menuDark = Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;
        if (_icon.Menu == null || _relanguage || _menuDark != menuDark)
        {
            _menuDark = menuDark;
            _relanguage = false;
            _icon.Menu = Menu(menuDark);   // built again only for a theme change (its icons) or another language
        }

        Sync();
    }

    /// <summary>The menu again, in the language chosen now.</summary>
    public void Relanguage()
    {
        _relanguage = true;
        Update();
    }

    private bool _menuDark, _relanguage;
    private NativeMenuItem? _widget, _pause;

    /// <summary>
    /// Brings the items that change up to date in place: replacing the menu while it closes after a click (Hide widget, Pause alerts) left it open.
    /// </summary>
    private void Sync()
    {
        var s = _h.S.Settings;
        var paused = _h.AlertsPaused;
        _widget!.Header = s.WidgetEnabled ? T.Get("tray.hideWidget") : T.Get("tray.showWidget");   // says what a click does: no check mark
        _pause!.IsVisible = s.AlertsEnabled;   // nothing to pause while alerts are off
        _pause.Header = paused is { } until ? T.Get("tray.resume", ("time", until.ToLocalTime().ToString("HH:mm"))) : T.Get("tray.pause");
        var icon = paused == null ? "alert_off" : "alert_on";
        if (_pauseIcon != icon)
        {
            _pauseIcon = icon;
            _pause.Icon = TrayIconArt.Glyph(icon, _menuDark);
        }
    }

    private string? _pauseIcon;

    public NativeMenu? CurrentMenu => _icon.Menu;

    private NativeMenu Menu(bool dark)
    {
        var s = _h.S.Settings;
        var m = new NativeMenu();
        m.Items.Add(new NativeMenuItem(T.Get("tray.open")) { Icon = TrayIconArt.Logo(), Command = new Act(() => _h.Open(null)) });   // the app's own logo
        _widget = Item("glance", "", dark, () => _h.ShowWidget(!s.WidgetEnabled));
        m.Items.Add(_widget);
        _pauseIcon = "alert_off";
        _pause = Item("alert_off", "", dark, () => _h.PauseAlerts(_h.AlertsPaused == null));
        m.Items.Add(_pause);
        m.Items.Add(Item("settings", T.Get("settings.title"), dark, _h.OpenTraySettings));   // the tray and widget settings, without the main window
        m.Items.Add(new NativeMenuItemSeparator());
        m.Items.Add(Item("sign_out", T.Get("tray.quit"), dark, _h.Quit));
        return m;
    }

    private static NativeMenuItem Item(string icon, string text, bool dark, Action click)
    {
        return new NativeMenuItem(text) { Icon = TrayIconArt.Glyph(icon, dark), Command = new Act(click) };
    }

    /// <summary>A menu item's action (a command, so tests can run it as a click does).</summary>
    private sealed class Act(Action a) : System.Windows.Input.ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => a();
    }

    public void Dispose()
    {
        Application.Current!.ActualThemeVariantChanged -= ThemeChanged;
        _icon.IsVisible = false;
        TrayIcon.SetIcons(Application.Current, []);
        _icon.Dispose();
    }
}
