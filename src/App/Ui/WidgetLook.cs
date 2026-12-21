// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The widget's own look, apart from the main window's: its theme (the app's, light or dark) and its card's background and text colors
/// (<see cref="Settings.WidgetTheme"/>, <see cref="Settings.WidgetBackground"/>, <see cref="Settings.WidgetText"/>). Set as resources on the
/// widget's window, so they reach its card and its gear's pop-up and nothing else.
/// </summary>
internal static class WidgetLook
{
    public const string App = "App", Light = "Light", Dark = "Dark";

    /// <summary>Muted text and the border, made from a custom text color: its alpha over the card.</summary>
    private const double MutedAlpha = .75, BorderAlpha = .2;

    /// <summary>The theme the widget asks for: null follows the app.</summary>
    public static ThemeVariant? Variant(Settings s) => s.WidgetTheme switch { Light => ThemeVariant.Light, Dark => ThemeVariant.Dark, _ => null };

    /// <summary>Applies the theme and colors to <paramref name="w"/>; an empty color takes the theme's own again.</summary>
    public static void Apply(Window w, Settings s)
    {
        var variant = Variant(s);
        if (w.RequestedThemeVariant != variant)
        {
            w.RequestedThemeVariant = variant;
        }

        Set(w, Surface, Theme.ParseHex(s.WidgetBackground));
        var text = Theme.ParseHex(s.WidgetText);
        Set(w, W.Text, text);
        Set(w, Muted, text is { } m ? Color.FromArgb((byte)Math.Round(MutedAlpha * 255), m.R, m.G, m.B) : null);
        Set(w, BorderKey, text is { } b ? Color.FromArgb((byte)Math.Round(BorderAlpha * 255), b.R, b.G, b.B) : null);
    }

    private static void Set(StyledElement e, string key, Color? c)
    {
        if (c is { } color)
        {
            e.Resources[key] = new SolidColorBrush(color);
        }
        else
        {
            e.Resources.Remove(key);
        }
    }

    /// <summary>
    /// The gear's Theme, Background and Text settings; <paramref name="dark"/> tells whether the widget is dark now (the defaults shown).
    /// Rebuilt when the theme changes, so the defaults follow it.
    /// </summary>
    public static Control Controls(Settings st, Func<bool> dark, Action save)
    {
        var host = new ContentControl();
        void Build()
        {
            var isDark = dark();
            var (_, _, _, background, text) = Theme.Defaults(isDark);
            var sp = new StackPanel { Spacing = Space.S };
            sp.Children.Add(Segmented([("App", App), ("Light", Light), ("Dark", Dark)], st.WidgetTheme is Light or Dark ? st.WidgetTheme : App, v =>
            {
                st.WidgetTheme = v;
                save();
                Build();
            }).With(c => c.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left));
            sp.Children.Add(Field("Background", st.WidgetBackground, background, isDark, v =>
            {
                st.WidgetBackground = v ?? "";
                save();
                Build();
            }));
            sp.Children.Add(Field("Text", st.WidgetText, text, isDark, v =>
            {
                st.WidgetText = v ?? "";
                save();
                Build();
            }));
            var fg = Theme.ParseHex(st.WidgetText) ?? text;
            var bg = Theme.ParseHex(st.WidgetBackground) ?? background;
            var ratio = ContrastRatio(fg, bg);
            if (ratio < Contrast.Minimum)
            {
                sp.Children.Add(Txt($"Contrast {ratio:0.0}:1 — below the 7.1:1 minimum", TextSize.Description, false, Muted));
            }

            host.Content = sp;
        }

        Build();
        return host;
    }

    /// <summary>A label, then [■ #RRGGBB] (the swatch opens the picker) and reset.</summary>
    private static Control Field(string label, string value, Color fallback, bool dark, Action<string?> set)
    {
        var name = Txt(label, TextSize.Description).With(t =>
        {
            t.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
            t.MinWidth = Widths.WidgetField;
        });
        var editor = ColorSettings.Editor(string.IsNullOrEmpty(value) ? null : value, fallback, dark, -1, set, withOpacity: false);
        var row = new DockPanel();
        DockPanel.SetDock(name, Dock.Left);
        row.Children.Add(name);
        row.Children.Add(editor);
        return row;
    }
}
