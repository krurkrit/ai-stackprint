// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Settings › Appearance: font family, base size, weights, log font and colors (the theme is switched in the side menu). Changes apply at once and are saved.</summary>
internal static class AppearanceSection
{
    /// <summary>The installed font names, read once: listing the system fonts takes a moment and the list does not change while the app runs.</summary>
    private static readonly Lazy<List<string>> _installed = new(() => [.. FontManager.Current.SystemFonts.Select(f => f.Name).Distinct().Order(StringComparer.OrdinalIgnoreCase)]);

    /// <summary>[−  size  +]: typed whole-number size, so one digit at a time works; the value is checked when the box is left or Enter is pressed.</summary>
    private static NumericUpDown SizeBox(double value, int min, int max, Action<double> set)
    {
        var box = Stepper(new NumericUpDown
        {
            Minimum = min,
            Maximum = max,
            Increment = 1,
            FormatString = "0",
            Value = (decimal)Math.Clamp(Math.Round(value), min, max)
        }, "00");
        box.ValueChanged += (_, e) =>
        {
            if (e.NewValue is not { } v)
            {
                return;
            }

            var n = Math.Clamp(Math.Round((double)v), min, max);
            if (Math.Abs(n - value) > 0.001)
            {
                value = n;
                set(n);
            }
        };
        return box;
    }

    public static Control Build(Ctx x)
    {
        var st = x.S.Settings;
        void Change(Action a)
        {
            a();
            SettingsStore.Save(st);
            x.Restyle();
        }

        var installed = _installed.Value;
        var monoKnown = new[] { "JetBrains Mono", "Cascadia Mono", "Cascadia Code", "Consolas", "Fira Code", "Fira Mono", "Source Code Pro", "Menlo", "Monaco", "SF Mono", "DejaVu Sans Mono", "Ubuntu Mono", "Courier New" };
        var monos = installed.Where(f => monoKnown.Contains(f, StringComparer.OrdinalIgnoreCase) || f.Contains("Mono", StringComparison.OrdinalIgnoreCase) || f.Contains("Code", StringComparison.OrdinalIgnoreCase)).ToList();

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions($"{Widths.Label},*"),
            RowSpacing = Space.L,
            ColumnSpacing = Space.XL
        };
        void Add(string label, Control c, string? hint = null)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var r = grid.RowDefinitions.Count - 1;
            var l = Txt(label, TextSize.Body, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center);
            var v = hint == null ? c : Row(c, Txt(hint, TextSize.Caption, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center));
            Grid.SetRow(l, r);
            Grid.SetRow(v, r);
            Grid.SetColumn(v, 1);
            grid.Children.Add(l);
            grid.Children.Add(v);
        }
        void Group(string name)
        {
            Add("", new Panel());
            grid.Children.RemoveAt(grid.Children.Count - 2);
            grid.Children.Add(Title(name, TextSize.Body).With(t =>
            {
                Grid.SetRow(t, grid.RowDefinitions.Count - 1);
                Grid.SetColumnSpan(t, 2);
            }));
        }

        Group("Fonts");
        var set = new FontRuleSet(st.Fonts);
        var controls = new List<FontSetting>();
        foreach (var role in FontRoles.All)
        {
            var list = role.Mono ? [.. monos.Concat(monoKnown).Distinct(StringComparer.OrdinalIgnoreCase)] : installed;
            var fs = new FontSetting(set, role.Key, list, edited =>
            {
                Change(() => { });
                foreach (var other in controls.Where(c => c != edited)) { other.Refresh(); }   // what links to the changed setting moved too
            });
            controls.Add(fs);
            Add(role.Label, fs.View.With(c => ToolTip.SetTip(c, role.Note)));
        }

        Group("Logs");
        var lines = new ToggleSwitch { IsChecked = st.LogLineNumbers };
        lines.IsCheckedChanged += (_, _) => Change(() => st.LogLineNumbers = lines.IsChecked == true);
        Add("Line numbers", Stated(lines, "Shown", "Hidden"), "Logs only; the config editor always shows them");
        Add("New log lines", SizeBox(Math.Max(1, st.FadeSeconds), 1, 60, n =>
        {
            st.FadeSeconds = (int)n;
            SettingsStore.Save(st);
        }), "How long new items stay highlighted (1–60 seconds).");

        Group("Motion");
        var motion = new ToggleSwitch { IsChecked = st.Animations };
        motion.IsCheckedChanged += (_, _) =>
        {
            st.Animations = Motion.Enabled = motion.IsChecked == true;
            SettingsStore.Save(st);
        };
        Add("Animations", Stated(motion, "On", "Off"), "Smooth transitions. Off shows changes at once.");

        var preview = new Border
        {
            CornerRadius = new CornerRadius(Radius.M),
            Padding = new Thickness(Space.XL),
            Child = new StackPanel
            {
                Spacing = Space.S,
                Children =
        {
            Title("Claude Code", TextSize.Page), Txt("Skills that apply in this project, with their level and source.", TextSize.Body),
            Txt("Emphasis text · format-code · Project level", TextSize.Body, true), Txt("Muted detail text", TextSize.Caption, false, Muted)
        }
            }
        }.Themed(Border.BackgroundProperty, Subtle);   // a tinted box, so its inner padding reads as a preview, not an indent

        var reset = Btn("Reset to defaults", () => Change(() =>
        {
            var d = SettingsStore.Defaults();
            st.Fonts.Clear();
            foreach (var (k, v) in d.Fonts) { st.Fonts[k] = v; }
            controls.ForEach(c => c.Refresh());
            st.LogLineNumbers = d.LogLineNumbers;
            st.Animations = d.Animations;
            st.Light = new();
            st.Dark = new();
            st.ChartColors = d.ChartColors;
        }), false, "arrow_reset");
        var resetColors = Btn("Reset colors", () => Change(() =>
        {
            foreach (var t in new[] { st.Light, st.Dark })
            {
                (t.Card, t.Main, t.Side, t.Top, t.Text, t.Muted, t.Border, t.Link) = (null, null, null, null, null, null, null, null);
                (t.Accent, t.Hover, t.Selection) = (null, null, null);
            }
        }), false, "arrow_reset").With(b => b.HorizontalAlignment = HorizontalAlignment.Left);   // every color above it; the chart colors keep theirs
        var resetChart = Btn("Reset chart colors", () => Change(() =>
        {
            st.Light.Chart = null;
            st.Dark.Chart = null;
            st.ChartColors = SettingsStore.Defaults().ChartColors;
        }), false, "arrow_reset").With(b => b.HorizontalAlignment = HorizontalAlignment.Left);   // both palettes and the generator
        var colors = new StackPanel { Spacing = Space.M, Children = { Titled("Colors", ColorSettings.Help), ColorSettings.Build(st, Change), resetColors } };
        var chart = new StackPanel { Spacing = Space.M, Children = { Titled("Chart colors", ChartPaletteSettings.Help), ChartPaletteSettings.Build(st, Change), resetChart } };
        return Section("text_font", "Appearance", Tabs(x, ("General", new StackPanel { Spacing = Space.XL, Children = { grid, preview } }),
            ("Colors", new StackPanel { Spacing = Space.XL, Children = { colors, chart } })), reset);
    }

    /// <summary>A group's title with an ⓘ after it that opens <paramref name="help"/> (what each row is for, kept off the page).</summary>
    private static Control Titled(string title, Func<Control> help)
    {
        var info = IconBtn("info", $"About {title.ToLowerInvariant()}", () => { });
        info.Flyout = InfoFlyout.Make(help(), PlacementMode.BottomEdgeAlignedLeft);
        info.VerticalAlignment = VerticalAlignment.Center;
        return Row(Title(title, TextSize.Body).With(t => t.VerticalAlignment = VerticalAlignment.Center), info);
    }

    /// <summary>
    /// General (fonts, logs, motion) and Colors (theme and chart colors). The tab is remembered (<see cref="Models.UiState.AppearanceTab"/>):
    /// each change rebuilds the page, which opens on it again.
    /// </summary>
    private static TabControl Tabs(Ctx x, params (string Name, Control Pane)[] panes)
    {
        var tabs = new TabControl
        {
            ItemsSource = panes.Select(p => new TabItem { Header = p.Name, Content = p.Pane }).ToArray(),
            SelectedIndex = Math.Max(0, Array.FindIndex(panes, p => p.Name == x.S.State.AppearanceTab)),
            Padding = new Thickness(0, Space.L, 0, 0)
        };
        tabs.SelectionChanged += (_, e) =>
        {
            if (e.Source == tabs)   // not a combo box inside a tab
            {
                x.S.State.AppearanceTab = panes[Math.Max(0, tabs.SelectedIndex)].Name;
            }
        };
        return tabs;
    }

    /// <summary>A switch with its state as text beside it, on the same middle line as the note after it (the switch's own text sits lower).</summary>
    private static Control Stated(ToggleSwitch sw, string on, string off)
    {
        sw.OnContent = sw.OffContent = null;
        sw.MinWidth = 0;
        sw.VerticalAlignment = VerticalAlignment.Center;
        var state = Txt(sw.IsChecked == true ? on : off, TextSize.Body).With(t => t.VerticalAlignment = VerticalAlignment.Center);
        sw.IsCheckedChanged += (_, _) => state.Text = sw.IsChecked == true ? on : off;
        return Row(sw, state);
    }

    private const string NotInstalled = " (not installed)";

    /// <summary>Font list; the chosen font and any listed font that is not installed are marked "(not installed)".</summary>
    internal static ComboBox FontCombo(List<string> fonts, string fallback, string current, Action<string> pick, string? first = null, List<string>? installedOnly = null, double width = Widths.Field)
    {
        var have = installedOnly ?? fonts;
        bool Has(string f) => f == first || have.Contains(f, StringComparer.OrdinalIgnoreCase);
        var names = fonts.ToList();
        if (!names.Contains(current) && !names.Contains(fallback))
        {
            names.Insert(0, current);
        }

        if (!names.Contains(fallback) && first == null)
        {
            names.Insert(0, fallback);
        }

        if (first != null && !names.Contains(first))
        {
            names.Insert(0, first);
        }

        string Label(string f) => Has(f) ? f : f + NotInstalled;
        var items = names.Select(Label).ToList();
        var c = Combo(items, Label(current), l => pick(l.EndsWith(NotInstalled) ? l[..^NotInstalled.Length] : l));
        c.MinWidth = 0;
        c.Width = width;
        return c;
    }

    internal static ComboBox Combo(List<string> items, string current, Action<string> pick)
    {
        var c = new ComboBox
        {
            ItemsSource = items,
            SelectedItem = items.Contains(current) ? current : items.FirstOrDefault(),
            MinWidth = Widths.Field
        };
        c.SelectionChanged += (_, _) => { if (c.SelectedItem is string s && s != current) { pick(s); } };
        return c;
    }
}
