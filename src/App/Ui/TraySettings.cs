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

    /// <summary>Keep running in the tray, and under it Start at login (greyed out while the tray is off).</summary>
    public static Control Tray(Settings st, Action changed)
    {
        var host = new ContentControl();
        void Build()
        {
            var sp = new StackPanel { Spacing = Space.XS };
            var login = Switch("Start at login", st.StartAtLogin, on =>
            {
                st.StartAtLogin = on;
                SettingsStore.Save(st);
                changed();
            }).With(Compact);
            Dim(login, st.TrayEnabled);
            var tray = Switch("Keep running in the tray", st.TrayEnabled, on =>
            {
                st.TrayEnabled = on;
                SettingsStore.Save(st);
                changed();
                Dim(login, on);
            }).With(Compact);
            // Start at login's switch sits under the tray switch's label: it depends on it (a fixed indent missed the label by a few pixels)
            var parent = ((Panel)tray).Children.OfType<ToggleSwitch>().First();
            parent.SizeChanged += (_, e) => login.Margin = new Thickness(e.NewSize.Width + parent.Margin.Right, 0, 0, 0);
            sp.Children.Add(tray);
            sp.Children.Add(login);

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

    /// <summary>
    /// The widget's gear: Always on top, background opacity, its own theme and colors (<see cref="WidgetLook"/>; <paramref name="dark"/>: whether
    /// the widget is dark now), then a check box per app and per window (<see cref="WidgetLines"/> lines, then scrolling).
    /// </summary>
    public static StackPanel Widget(AppState s, LimitsService limits, Action changed, Func<bool> dark)
    {
        var st = s.Settings;
        void Save()
        {
            SettingsStore.Save(st);
            changed();
        }

        var sp = new StackPanel { Spacing = Space.S };
        sp.Children.Add(Box("Always on top", st.WidgetOnTop, on =>
        {
            st.WidgetOnTop = on;
            Save();
        }));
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
        var row = new DockPanel();   // the label, the slider and its value on one line
        var name = Txt("Opacity", TextSize.Small).With(t =>
        {
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Margin = new Thickness(0, 0, Space.M, 0);
        });
        DockPanel.SetDock(name, Dock.Left);
        DockPanel.SetDock(value, Dock.Right);
        row.Children.Add(name);
        row.Children.Add(value);
        row.Children.Add(slider);
        sp.Children.Add(row);
        sp.Children.Add(Label("Theme", top: true));
        sp.Children.Add(WidgetLook.Controls(st, dark, Save));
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
            var appBox = Box(d.Name, !st.WidgetShow.TryGetValue(d.Id, out var shownList) || shownList.Count > 0, on =>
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
            var grid = new Avalonia.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(Widths.SubOption, 0, 0, 0) };   // two windows a line
            foreach (var w in windows)
            {
                var sub = Box(w, WidgetRows.Shows(st, d.Id, w), on =>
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
                });
                subs.Add(sub);
                grid.Children.Add(sub);
            }

            if (grid.Children.Count > 0)
            {
                list.Children.Add(grid);
            }
        }

        var scroll = new ScrollViewer { Content = list, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        void Fit(object? sender, EventArgs e)
        {
            if (list.Children.Any(c => c.Bounds.Height <= 0))
            {
                return;
            }

            list.LayoutUpdated -= Fit;
            var bottoms = new List<double>();   // where each line ends: an app's, or a line of two windows
            foreach (var c in list.Children)
            {
                var lines = c is Avalonia.Controls.Primitives.UniformGrid g ? (g.Children.Count + 1) / 2 : 1;
                for (var n = 1; n <= lines; n++)
                {
                    bottoms.Add(c.Bounds.Y + c.Bounds.Height * n / lines);
                }
            }

            if (bottoms.Count > WidgetLines)
            {
                scroll.MaxHeight = bottoms[WidgetLines - 1] + Space.XS / 2;   // whole lines; a sliver of the next says there is more
            }
        }

        list.LayoutUpdated += Fit;
        return scroll;
    }

    /// <summary>
    /// A switch row as tall as the widget's check boxes. The switch is 44 high with its 20 px track at 14–34 (room for a header above it): negative
    /// margins take that room back without shrinking the switch, which cut its track.
    /// </summary>
    private static void Compact(Control row)
    {
        foreach (var sw in ((Panel)row).Children.OfType<ToggleSwitch>())
        {
            sw.Margin = new Thickness(0, -Space.L, sw.Margin.Right, -Space.M);   // a 24 px row (44 - 12 - 8), the track in its middle; the gap to its label stays
        }
    }

    /// <summary>Greys out <paramref name="c"/> and stops its input while what it depends on is off (<paramref name="on"/> false).</summary>
    public static void Dim(Control c, bool on)
    {
        c.IsEnabled = on;
        c.Opacity = on ? 1 : Sizes.Dimmed;   // labels are text blocks, which a disabled parent does not grey
    }

    /// <summary>A check box in the widget's text size.</summary>
    private static CheckBox Box(string label, bool on, Action<bool> set) => Check(label, on, set).With(c => c.FontSize = Size(TextSize.Small));

    private static TextBlock Label(string text, bool top) =>
        Txt(text, TextSize.Caption, false, Muted).With(t => t.Margin = new Thickness(0, top ? Space.S : 0, 0, 0));

    /// <summary>
    /// A switch and then its label, and under the label what it does (<paramref name="note"/>), so the two read as one. The switch is on the left like every
    /// other switch in Settings (it was at the far right, away from its label on a wide page).
    /// </summary>
    public static Control Switch(string label, bool on, Action<bool> set, string? note = null)
    {
        var sw = new ToggleSwitch { IsChecked = on, OnContent = null, OffContent = null, MinWidth = 0, VerticalAlignment = VerticalAlignment.Center };
        sw.IsCheckedChanged += (_, _) => set(sw.IsChecked == true);
        var d = new DockPanel();
        DockPanel.SetDock(sw, Dock.Left);
        sw.Margin = new Thickness(0, 0, Space.M, 0);
        d.Children.Add(sw);
        var text = new StackPanel { Spacing = Space.XXS, VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(Txt(label, TextSize.Small));
        if (note != null)
        {
            text.Children.Add(Txt(note, TextSize.Caption, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap));
        }

        d.Children.Add(text);
        return d;
    }
}
