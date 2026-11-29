// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The tray switches (<see cref="Tray"/>: Settings › Tray and the tray menu's Settings) and the widget's own settings (<see cref="Widget"/>: its
/// gear pop-up). Each change is saved at once and then applied by the callback.
/// </summary>
internal static class TraySettings
{
    /// <summary>The widget's app and window switches show this many lines, then scroll.</summary>
    public const int WidgetLines = 10;

    /// <summary>Keep running in the tray, and under it Start at login (only with the tray on).</summary>
    public static Control Tray(Settings st, Action changed)
    {
        var host = new ContentControl();
        void Build()
        {
            var sp = new StackPanel { Spacing = Space.S };
            sp.Children.Add(Switch("Keep running in the tray", st.TrayEnabled, on =>
            {
                st.TrayEnabled = on;
                SettingsStore.Save(st);
                changed();
                Avalonia.Threading.Dispatcher.UIThread.Post(Build);   // Start at login is there only while the tray is on
            }));
            if (st.TrayEnabled)
            {
                sp.Children.Add(Switch("Start at login", st.StartAtLogin, on =>
                {
                    st.StartAtLogin = on;
                    SettingsStore.Save(st);
                    changed();
                }).With(c => c.Margin = new Thickness(Widths.SubOption, 0, 0, 0)));
            }

            if (OperatingSystem.IsLinux())
            {
                sp.Children.Add(Txt("Linux: the tray needs KDE, or GNOME's AppIndicator extension.", TextSize.Caption, false, Muted)
                    .With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap));
            }

            host.Content = sp;
        }

        Build();
        return host;
    }

    /// <summary>The widget's gear: Always on top, background opacity, then a check box per app and per window (<see cref="WidgetLines"/> lines, then scrolling).</summary>
    public static StackPanel Widget(AppState s, LimitsService limits, Action changed)
    {
        var st = s.Settings;
        void Save()
        {
            SettingsStore.Save(st);
            changed();
        }

        var sp = new StackPanel { Spacing = Space.S };
        sp.Children.Add(Check("Always on top", st.WidgetOnTop, on =>
        {
            st.WidgetOnTop = on;
            Save();
        }));
        sp.Children.Add(Label("Opacity", top: true));
        var value = Txt($"{st.WidgetOpacity}%", TextSize.Small).With(t =>
        {
            t.MinWidth = Widths.WidgetPercent;   // "100%" may be wider in some fonts: it grows instead of wrapping
            t.TextWrapping = Avalonia.Media.TextWrapping.NoWrap;
            t.Margin = new Thickness(Space.S, 0, 0, 0);
            t.TextAlignment = Avalonia.Media.TextAlignment.Right;
            t.VerticalAlignment = VerticalAlignment.Center;
        });
        var slider = new Slider
        {
            Minimum = UsageWidget.OpacityMin,
            Maximum = 100,
            TickFrequency = UsageWidget.OpacityStep,
            SmallChange = UsageWidget.OpacityStep,
            LargeChange = UsageWidget.OpacityStep * 2,
            IsSnapToTickEnabled = true,
            Value = Math.Clamp(st.WidgetOpacity, UsageWidget.OpacityMin, 100)
        };
        slider.ValueChanged += (_, e) =>
        {
            st.WidgetOpacity = (int)Math.Round(e.NewValue);
            value.Text = $"{st.WidgetOpacity}%";
            Save();
        };
        var row = new DockPanel();
        DockPanel.SetDock(value, Dock.Right);
        row.Children.Add(value);
        row.Children.Add(slider);
        sp.Children.Add(row);
        sp.Children.Add(Label("Show", top: true));
        sp.Children.Add(Apps(s, limits, Save));
        return sp;
    }

    /// <summary>A check box per app with live limits on, and under it one per window; a scroll view <see cref="WidgetLines"/> lines tall.</summary>
    private static Control Apps(AppState s, LimitsService limits, Action save)
    {
        var st = s.Settings;
        var list = new StackPanel { Margin = new Thickness(0, 0, Space.L, 0) };   // room for the scroll bar
        var apps = st.LimitsEnabled.Select(s.Def).OfType<AppDefinition>().Where(LimitsView.Has).ToList();
        if (apps.Count == 0)
        {
            return Txt("Turn on live limits for an app first.", TextSize.Small, false, Muted);
        }

        foreach (var d in apps)
        {
            var windows = limits.Status(d.Id).Data?.Windows.Select(w => w.Name).ToList() ?? [];
            var subs = new List<CheckBox>();
            var quiet = false;   // a switch set by the other switches, not by the user
            var appBox = Check(d.Name, !st.WidgetShow.TryGetValue(d.Id, out var shownList) || shownList.Count > 0, on =>
            {
                if (quiet)
                {
                    return;
                }

                if (on)
                {
                    st.WidgetShow.Remove(d.Id);
                }
                else
                {
                    st.WidgetShow[d.Id] = [];
                }

                quiet = true;
                subs.ForEach(t => t.IsChecked = on);
                quiet = false;
                save();
            });
            list.Children.Add(appBox);
            foreach (var w in windows)
            {
                var sub = Check(w, WidgetRows.Shows(st, d.Id, w), on =>
                {
                    if (quiet)
                    {
                        return;
                    }

                    var set = windows.Where(x => WidgetRows.Shows(st, d.Id, x)).ToHashSet();
                    if (on)
                    {
                        set.Add(w);
                    }
                    else
                    {
                        set.Remove(w);
                    }

                    if (set.Count == windows.Count)
                    {
                        st.WidgetShow.Remove(d.Id);
                    }
                    else
                    {
                        st.WidgetShow[d.Id] = [.. windows.Where(set.Contains)];
                    }

                    quiet = true;
                    appBox.IsChecked = set.Count > 0;   // the app is on while any of its windows shows
                    quiet = false;
                    save();
                }).With(c => c.Margin = new Thickness(Widths.SubOption, 0, 0, 0));
                subs.Add(sub);
                list.Children.Add(sub);
            }
        }

        var scroll = new ScrollViewer { Content = list, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        void Fit(object? sender, EventArgs e)
        {
            if (list.Children.Count <= WidgetLines)
            {
                list.LayoutUpdated -= Fit;
                return;
            }

            var last = list.Children[WidgetLines - 1];
            if (last.Bounds.Height > 0)
            {
                list.LayoutUpdated -= Fit;
                scroll.MaxHeight = last.Bounds.Bottom + Space.XS / 2;   // three whole lines; a sliver of the fourth says there is more
            }
        }

        list.LayoutUpdated += Fit;
        return scroll;
    }

    private static TextBlock Label(string text, bool top) =>
        Txt(text, TextSize.Caption, false, Muted).With(t => t.Margin = new Thickness(0, top ? Space.S : 0, 0, 0));

    /// <summary>A switch with its label on the left, and under the label what it does (<paramref name="note"/>), so the two read as one.</summary>
    public static Control Switch(string label, bool on, Action<bool> set, string? note = null)
    {
        var sw = new ToggleSwitch { IsChecked = on, OnContent = null, OffContent = null, MinWidth = 0, VerticalAlignment = VerticalAlignment.Center };
        sw.IsCheckedChanged += (_, _) => set(sw.IsChecked == true);
        var d = new DockPanel();
        DockPanel.SetDock(sw, Dock.Right);
        d.Children.Add(sw);
        var text = new StackPanel { Spacing = Space.XXS, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Space.L, 0) };
        text.Children.Add(Txt(label, TextSize.Small));
        if (note != null)
        {
            text.Children.Add(Txt(note, TextSize.Caption, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap));
        }

        d.Children.Add(text);
        return d;
    }
}
