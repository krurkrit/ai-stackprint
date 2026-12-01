// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The tray, the usage widget, its settings, closing to the tray and alerts, with a fake lifetime, login entry and notifier (nothing touches this machine).</summary>
public sealed partial class TrayWidgetTests : IDisposable
{
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");
    private readonly FakeHome _home = new();
    private readonly FakeLifetime _life = new();
    private readonly FakeLogin _login = new();
    private readonly FakeNotifier _notes = new();
    private readonly ILoginItem _realLogin = LoginItem.Current;
    private readonly INotifier _realNotifier = Notifier.Current;
    private readonly List<AppHost> _hosts = [];

    public TrayWidgetTests()
    {
        LoginItem.Current = _login;
        Notifier.Current = _notes;
    }

    public void Dispose()
    {
        foreach (var h in _hosts)
        {
            h.Quit();   // stops its timers and pipe listener, so nothing of this test runs into the next one
        }

        LoginItem.Current = _realLogin;
        Notifier.Current = _realNotifier;
        Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        Theme.Appearance(Application.Current, SettingsStore.Defaults());
        _home.Dispose();
    }

    /// <summary>A host with live limits on for Claude Code and Codex and the readings of the mockup (Thursday 08:42 is "now" only in the texts' shape).</summary>
    private AppHost Host(bool tray = true, Action<Models.Settings>? set = null)
    {
        var h = new AppHost(_life, tray ? ["--tray"] : []) { Pipe = "AiStackprint-test-" + Guid.NewGuid().ToString("N")[..8] };
        _hosts.Add(h);
        h.S.Settings.LimitsEnabled = ["claude-code", "codex-cli"];
        h.S.Settings.TrayEnabled = tray;
        set?.Invoke(h.S.Settings);
        var now = DateTime.Now;
        h.Limits.Seed("claude-code", new(LimitState.Ok, new("Max", [new("5-hour", 75, now.AddHours(2)), new("Weekly", 66, now.AddDays(4))], now), null, null, false));
        h.Limits.Seed("codex-cli", new(LimitState.Ok, new("Plus", [new("Weekly", 21, now.AddDays(4))], now), null, null, false));
        h.Start(tray ? ["--tray"] : []);
        return h;
    }

    [AvaloniaTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public void The_widget_shows_each_limit_with_its_bar_and_line_in_both_themes(string theme)
    {
        var h = Host(set: s =>
        {
            s.WidgetEnabled = true;
            s.WidgetOpacity = 70;
        });
        Application.Current!.RequestedThemeVariant = theme == "dark" ? ThemeVariant.Dark : ThemeVariant.Light;   // after the host: it applies the settings' theme
        var w = Assert.IsType<UsageWidget>(h.Widget);
        Dispatcher();
        var texts = Ui.Texts(w);
        Assert.Contains("Claude Code", texts);
        Assert.Contains("Max", texts);
        Assert.Contains("Codex", texts.Select(t => t.Split(' ')[0]));
        Assert.Contains("75%", texts);
        Assert.Contains("66%", texts);
        Assert.Contains(texts, t => t.StartsWith("Updated ", StringComparison.Ordinal));
        Assert.DoesNotContain(texts, t => t.Contains("Usage limits", StringComparison.Ordinal));   // the first line is the time only
        Assert.Contains(texts, t => t.StartsWith("Full about ", StringComparison.Ordinal));   // 75 % well before its reset: it warns
        Assert.Equal(3, w.GetVisualDescendantsOf<WidgetBar>().Count);
        Assert.Equal(Widths.Widget, w.Bounds.Width);   // a fixed width: long lines end in "…" instead of widening it
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            w.CaptureRenderedFrame()?.Save(Path.Combine(_out, $"feature-tray-widget-{theme}.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
        }

        h.Quit();
    }

    [AvaloniaFact]
    public void A_failed_reading_keeps_the_last_one_and_says_when_it_was_taken()
    {
        var h = Host(set: s => s.WidgetEnabled = true);
        var old = h.Limits.Status("claude-code").Data!;
        h.Limits.Seed("claude-code", new(LimitState.Offline, old, null, "Cannot reach the provider (offline?).", false));
        Dispatcher();
        var texts = Ui.Texts(h.Widget!);
        Assert.Contains(texts, t => t.StartsWith("as of ", StringComparison.Ordinal));
        Assert.Contains("Cannot reach the provider (offline?).", texts);
        h.Quit();
    }

    [AvaloniaFact]
    public void The_settings_write_which_limits_show_the_opacity_and_the_switches()
    {
        var h = Host();
        var changed = 0;
        var panel = TraySettings.Widget(h.S, h.Limits, () => changed++, () => false);
        var win = Ui.Show(WidgetCard.Make("Widget", () => { }, panel).With(c => { c.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left; c.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top; }));   // as the gear shows it
        Dispatcher();
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            win.CaptureRenderedFrame()?.Save(Path.Combine(_out, "feature-widget-settings.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
        }

        Cb(panel, "5-hour").IsChecked = false;
        Assert.Equal(["Weekly"], h.S.Settings.WidgetShow["claude-code"]);
        Cb(panel, "Weekly").IsChecked = false;   // Claude Code's last window off: the app goes off too
        Assert.False(Cb(panel, "Claude Code").IsChecked);
        Cb(panel, "Claude Code").IsChecked = true;   // and on again shows all its windows
        Assert.False(h.S.Settings.WidgetShow.ContainsKey("claude-code"));
        Assert.True(Cb(panel, "5-hour").IsChecked);
        Cb(panel, "Codex CLI").IsChecked = false;
        Assert.Empty(h.S.Settings.WidgetShow["codex-cli"]);
        panel.GetVisualDescendantsOf<Slider>()[0].Value = 55;
        Assert.Equal(55, h.S.Settings.WidgetOpacity);
        Assert.True(h.S.Settings.WidgetOnTop);   // on by default
        Cb(panel, "Always on top").IsChecked = false;
        Assert.False(h.S.Settings.WidgetOnTop);
        var list = panel.GetVisualDescendantsOf<ScrollViewer>().Single(v => v.FindAncestorOfType<TextBox>() == null);   // not a color box's own
        Assert.True(double.IsPositiveInfinity(list.MaxHeight));   // five lines: all show (a scroll only past ten)
        Assert.True(changed >= 4);
        Assert.Contains("widgetOpacity", File.ReadAllText(Path.Combine(DataFolder.Root, "settings.json")));
        win.Close();
        h.Quit();
    }

    [AvaloniaFact]
    public void The_widget_has_its_own_theme_and_colors_apart_from_the_main_window()
    {
        var h = Host(set: s =>
        {
            s.WidgetEnabled = true;
            s.WidgetTheme = "Dark";
            s.WidgetBackground = "#102030";
            s.WidgetText = "#F0E0D0";
        });
        Dispatcher();
        var w = h.Widget!;
        var app = Avalonia.Application.Current!.ActualThemeVariant;
        Assert.Equal(Avalonia.Styling.ThemeVariant.Dark, w.ActualThemeVariant);
        Assert.Equal(Avalonia.Media.Color.Parse("#102030"), ((Avalonia.Media.ISolidColorBrush)w.Resources[W.Surface]!).Color);
        Assert.Equal(Avalonia.Media.Color.Parse("#F0E0D0"), ((Avalonia.Media.ISolidColorBrush)w.Resources[W.Text]!).Color);
        Assert.True(w.Resources.ContainsKey(W.Muted));   // muted text and the border are made from the text color
        Assert.Equal(app, Avalonia.Application.Current.ActualThemeVariant);   // the app keeps its own
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            w.CaptureRenderedFrame()?.Save(Path.Combine(_out, "feature-widget-own-colors.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
        }

        var panel = TraySettings.Widget(h.S, h.Limits, h.Apply, () => w.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark);
        var win = Ui.Show(WidgetCard.Make("Widget", () => { }, panel));
        Ui.Click(panel.GetVisualDescendantsOf<Button>().First(b => b.Content as string == "Light"));
        Dispatcher();
        Assert.Equal("Light", h.S.Settings.WidgetTheme);
        Assert.Equal(Avalonia.Styling.ThemeVariant.Light, w.ActualThemeVariant);
        h.S.Settings.WidgetBackground = "";
        h.S.Settings.WidgetText = "";
        h.S.Settings.WidgetTheme = "App";
        h.Apply();
        Dispatcher();
        Assert.False(w.Resources.ContainsKey(W.Surface));   // empty: the theme's own colors again
        Assert.False(w.Resources.ContainsKey(W.Text));
        Assert.Equal(app, w.ActualThemeVariant);   // App: the same as the main window
        win.Close();
        h.Quit();
    }

    /// <summary>The check box labelled <paramref name="label"/> (the first, top down).</summary>
    private static CheckBox Cb(Control root, string label) => root.GetVisualDescendantsOf<CheckBox>().First(b => b.Content as string == label);

    /// <summary>The switch beside <paramref name="label"/> (<see cref="TraySettings.Switch"/>).</summary>
    private static ToggleSwitch Sw(Control root, string label) =>
        root.GetVisualDescendantsOf<DockPanel>().Where(d => d.Children.OfType<ToggleSwitch>().Any() && Ui.Texts(d).Contains(label)).Select(d => d.Children.OfType<ToggleSwitch>().First()).First();

    [AvaloniaFact]
    public void The_tray_menu_lists_its_items_and_they_act()
    {
        var h = Host();
        var menu = h.Tray!.CurrentMenu!;
        var items = menu.Items.OfType<NativeMenuItem>().Where(i => i is not NativeMenuItemSeparator).Select(i => i.Header).ToList();
        Assert.Equal(["Open AI Stackprint", "Show widget", "Pause alerts for 1 hour", "Settings", "Quit"], items);   // no usage line: a narrow menu (the tooltip has it)
        Assert.Single(menu.Items.OfType<NativeMenuItemSeparator>());

        var before = h.Tray.CurrentMenu;
        Run(h, "Show widget");
        Assert.Same(before, h.Tray.CurrentMenu);   // updated in place: a menu replaced while it closes after the click stayed open
        Assert.True(h.S.Settings.WidgetEnabled);
        Assert.NotNull(h.Widget);
        Run(h, "Pause alerts for 1 hour");
        Assert.NotNull(h.AlertsPaused);
        Assert.StartsWith("Resume (paused to ", Header(h, 2));
        Assert.Equal("Hide widget", Header(h, 1));   // the item says what a click does
        Run(h, "Hide widget");   // hidden again: Settings opens its own small window, not the main window
        Run(h, "Settings");
        Assert.NotNull(h.SettingsWindow);
        Assert.Null(h.Main);
        Run(h, "Quit");
        Assert.True(h.Quitting);
        Assert.Equal(1, _life.Shutdowns);
    }

    [AvaloniaFact]
    public void Closing_the_window_hides_it_in_the_tray_and_a_notification_says_so_once_a_run()
    {
        var h = Host(tray: true);
        h.Open(null);
        var main = h.Main!;
        main.Close();   // programmatic: a script closing it quits
        Assert.True(h.Quitting);

        var again = Host(tray: true);
        again.Open(null);
        Assert.True(again.WentToTray());
        var told = Assert.Single(_notes.Sent, a => a.Kind == AlertKind.InTray);   // a system notification: a click opens the window as it was left
        Assert.False(told.Pause);
        Assert.Equal("aistackprint:open", Notifier.OpenLink(told.AppId));
        Assert.False(again.WentToTray());   // once a run
        again.Main!.ToTray();
        Assert.True(again.Main.InTray);
        Assert.True(again.KeepsRunning);
        again.Open("Usage");
        Assert.False(again.Main.InTray);
        again.Quit();
    }

    [AvaloniaFact]
    public void With_the_tray_off_the_window_quits_and_nothing_stays_behind()
    {
        var h = Host(tray: false);
        Assert.Null(h.Tray);
        Assert.False(h.KeepsRunning);
        Assert.Equal(ShutdownMode.OnMainWindowClose, _life.ShutdownMode);
        Assert.False(_login.IsOn);
        h.Main!.Close();
        Assert.True(h.Quitting);
    }

    [AvaloniaFact]
    public void Start_at_login_writes_the_entry_only_while_the_tray_is_on()
    {
        var h = Host(set: s => s.StartAtLogin = true);
        Assert.True(_login.IsOn);
        Assert.Equal(ShutdownMode.OnExplicitShutdown, _life.ShutdownMode);
        h.S.Settings.TrayEnabled = false;
        h.Apply();
        Assert.False(_login.IsOn);
        Assert.Null(h.Tray);
        h.Quit();
    }

    [AvaloniaFact]
    public void A_limit_crossing_its_threshold_sends_one_alert_through_the_notifier()
    {
        var h = Host();
        Dispatcher();
        _notes.Sent.Clear();
        var now = DateTime.Now;
        h.Limits.Seed("claude-code", new(LimitState.Ok, new("Max", [new("5-hour", 96, now.AddHours(2)), new("Weekly", 66, now.AddDays(4))], now.AddSeconds(5)), null, null, false));
        Dispatcher();
        Assert.Contains(_notes.Sent, a => a.Kind == AlertKind.ShortNearlyFull && a.Title == "Claude Code: 5-hour limit at 96%");
        var count = _notes.Sent.Count;
        h.Limits.Seed("claude-code", h.Limits.Status("claude-code"));
        Dispatcher();
        Assert.Equal(count, _notes.Sent.Count);   // at most once
        Assert.True(_notes.Registered);
        h.Quit();
    }

    [AvaloniaFact]
    public void A_second_start_and_a_notification_button_reach_the_running_copy()
    {
        Assert.Equal("show", SingleInstance.Message([]));
        Assert.Equal("show App:claude-code", SingleInstance.Message(["aistackprint:open/App:claude-code"]));
        Assert.Equal("pause", SingleInstance.Message([Notifier.PauseLink]));
        Assert.Equal("show Usage", SingleInstance.Message(["--open", "Usage"]));
        var pipe = "AiStackprint-test-" + Guid.NewGuid().ToString("N")[..8];
        using var stop = new CancellationTokenSource();
        string? got = null;
        var listen = SingleInstance.Listen(pipe, m => got = m, stop.Token);
        Assert.True(SingleInstance.Send(pipe, "show App:codex-cli"));
        Ui.WaitUntil(() => got != null);
        Assert.Equal("show App:codex-cli", got);
        stop.Cancel();
        Assert.False(SingleInstance.Send("AiStackprint-none-" + Guid.NewGuid().ToString("N")[..8], "show"));
        _ = listen;
    }

    [AvaloniaFact]
    public void The_toast_carries_the_alert_and_its_buttons_as_links()
    {
        var xml = Notifier.WindowsToast.Xml(new(AlertKind.ShortNearlyFull, "k", "claude-code", "Claude Code: 5-hour limit at 80%", "It resets at 10:40 & soon.", true));
        Assert.Contains("<text>Claude Code: 5-hour limit at 80%</text>", xml);
        Assert.Contains("10:40 &amp; soon.", xml);
        Assert.DoesNotContain("<image", xml);   // the icon and "AI Stackprint" are only in the header Windows draws; the body is only the alert
        Assert.Contains("launch=\"aistackprint:open/Usage:claude-code\"", xml);   // a click on the toast opens the page: no Open button
        Assert.DoesNotContain("content=\"Open\"", xml);
        Assert.Contains("arguments=\"aistackprint:pause\"", xml);
        Assert.DoesNotContain("<actions>", Notifier.WindowsToast.Xml(new(AlertKind.Reset, "k", "x", "t", "b", false)));
    }

    [AvaloniaTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public void The_notice_and_an_alert_pop_up_look_like_the_mockups(string theme)
    {
        Application.Current!.RequestedThemeVariant = theme == "dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var n = new TrayNotice(() => { });
        n.Show();
        Assert.Contains("Still running in the tray", Ui.Texts(n));
        Assert.Equal(["Got it", "Quit now"], Ui.ButtonTexts(n));
        var alert = Ui.Show(TrayNotice.Card(AlertPopup.Body(new(AlertKind.RunsOutEarly, "k", "claude-code", "Claude Code: weekly limit runs out early",
            "At this pace it's reached Sun 01:40, 2 d 15 h before the reset. Slow to 10.0% a day to last.", false), _ => { })));
        alert.Width = Widths.Widget;
        alert.SizeToContent = SizeToContent.Height;   // as the real pop-up
        Dispatcher();
        Assert.Empty(Ui.ButtonTexts(alert));   // no Open: a click on the pop-up opens the page
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            n.CaptureRenderedFrame()?.Save(Path.Combine(_out, $"feature-tray-notice-{theme}.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
            alert.CaptureRenderedFrame()?.Save(Path.Combine(_out, $"feature-tray-alert-{theme}.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
        }

        n.Close();
        alert.Close();
    }

    private static void Run(AppHost h, string header) =>
        h.Tray!.CurrentMenu!.Items.OfType<NativeMenuItem>().First(i => i.Header == header || i.Header!.StartsWith(header, StringComparison.Ordinal)).Command!.Execute(null);

    private static string Header(AppHost h, int i) => ((NativeMenuItem)h.Tray!.CurrentMenu!.Items.Where(x => x is NativeMenuItem and not NativeMenuItemSeparator).ElementAt(i)).Header!;

    private static void Dispatcher() => Avalonia.Threading.Dispatcher.UIThread.RunJobs();
}

internal static class VisualFind
{
    public static List<T> GetVisualDescendantsOf<T>(this Visual v) => [.. Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(v).OfType<T>()];
}
