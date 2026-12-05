// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Settings › Tray: the tray switches (<see cref="TraySettings.Tray"/>), then the "Alerts" card: active hours and the alert rules.</summary>
internal static partial class LimitsView
{
    private static readonly string[] _hourModes = ["Any time", "Only between", "Not between"];
    private static readonly string[] _modeIds = ["always", "only", "not"];
    private static readonly string[] _dayChoices = ["Every day", "Weekdays", "Weekends"];
    private static readonly int[][] _dayLists = [[], [1, 2, 3, 4, 5], [0, 6]];

    public static Control TraySettingsPage(Ctx x) => new StackPanel
    {
        Spacing = Space.XL,
        Children = { Section("tray", "Tray", TraySettings.Tray(x.S.Settings, () => x.Host?.Apply())), AlertsCard(x) }
    };

    private static Control AlertsCard(Ctx x)
    {
        var st = x.S.Settings;
        void Save()
        {
            SettingsStore.Save(st);
            x.Host?.Apply();
        }

        var rules = new StackPanel { Spacing = Space.M };   // greyed out while Send alerts is off
        rules.Children.Add(ActiveHours(st.AlertHours, Save));
        foreach (var r in st.AlertRules)
        {
            var scope = r.App == AlertRules.AllApps ? "" : $" · only {x.S.Def(r.App)?.Name ?? r.App}";
            rules.Children.Add(TraySettings.Switch(r.Name.Length > 0 ? r.Name : AlertRuleText.Sentence(r), r.On, on =>
            {
                r.On = on;
                Save();
            }, AlertRuleText.Sentence(r) + scope + (r.Hours is { } h ? $" · {AlertRuleText.Hours(h)}" : "")));
        }

        rules.Children.Add(Txt("Each rule alerts at most once per window. To change a rule's values or add one, edit \"alertRules\" in settings.json "
            + "(each field is described in the app's default settings); the rule editor comes later.", TextSize.Caption, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap));
        TraySettings.Dim(rules, st.AlertsEnabled);
        return Section("warning", "Alerts", new StackPanel
        {
            Spacing = Space.M,
            Children =
            {
                Txt("Notifications on this computer only, nothing is sent anywhere. They come while the tray is on or the window is open; Do Not Disturb applies.", TextSize.Small, false, Muted),
                TraySettings.Switch("Send alerts", st.AlertsEnabled, on =>
                {
                    st.AlertsEnabled = on;
                    Save();
                    TraySettings.Dim(rules, on);
                }),
                rules
            }
        });
    }

    /// <summary>"Active hours": any time, only between or not between two times, on every day, weekdays or weekends.</summary>
    private static Control ActiveHours(AlertHours h, Action save)
    {
        TextBox Time(string value, Action<string> set)
        {
            var box = new TextBox { Text = value, Width = Widths.FieldS, PlaceholderText = "HH:mm" };
            box.LostFocus += (_, _) =>
            {
                if (TimeSpan.TryParseExact(box.Text?.Trim(), [@"hh\:mm", @"h\:mm"], CultureInfo.InvariantCulture, out var t) && t < TimeSpan.FromDays(1))
                {
                    value = t.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
                    set(value);
                    save();
                }

                box.Text = value;   // a time that cannot be read goes back to the saved one
            };
            return box;
        }

        static ComboBox Pick(string[] items, int selected, Action<int> picked)
        {
            var c = new ComboBox { ItemsSource = items, SelectedIndex = selected };
            c.SelectionChanged += (_, _) =>
            {
                if (c.SelectedIndex >= 0)
                {
                    picked(c.SelectedIndex);
                }
            };
            return c;
        }

        var from = Time(h.From, v => h.From = v);
        var to = Time(h.To, v => h.To = v);
        var days = Array.FindIndex(_dayLists, d => d.Order().SequenceEqual(h.Days.Order()));
        var dayPick = Pick([.. days < 0 ? _dayChoices.Append("Chosen days") : _dayChoices], days < 0 ? _dayChoices.Length : days, i =>
        {
            if (i < _dayLists.Length)
            {
                h.Days = [.. _dayLists[i]];
                save();
            }
        });
        var times = Row(from, Txt("and", TextSize.Small, false, Muted), to, dayPick);
        var mode = Math.Max(0, Array.IndexOf(_modeIds, h.Mode));
        TraySettings.Dim(times, mode > 0);
        var modePick = Pick(_hourModes, mode, i =>
        {
            h.Mode = _modeIds[i];
            TraySettings.Dim(times, i > 0);
            save();
        });
        return new StackPanel
        {
            Spacing = Space.XS,
            Children =
            {
                Row(Txt("Active hours", TextSize.Small), modePick, times),
                Txt("Outside them no rule is checked, and what came due then is skipped: it is not sent later.", TextSize.Caption, false, Muted)
            }
        };
    }
}
