// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Models;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Active hours (<see cref="AlertHours"/>): any time, only between or not between two times, on every day, weekdays or weekends. Settings › Alerts and the rule dialog.</summary>
internal static class AlertHoursPick
{
    private static string[] Modes => [T.Get("hours.any"), T.Get("hours.only"), T.Get("hours.not")];
    private static readonly string[] _modeIds = ["always", "only", "not"];
    private static string[] DayChoices => [T.Get("hours.everyDay"), T.Get("hours.weekdays"), T.Get("hours.weekends")];
    private static readonly int[][] _dayLists = [[], [1, 2, 3, 4, 5], [0, 6]];

    /// <summary>The mode, the two times and the days, on one line; <paramref name="changed"/> after each change.</summary>
    public static Control Build(AlertHours h, Action changed)
    {
        var from = Time(h.From, v => h.From = v, changed);
        var to = Time(h.To, v => h.To = v, changed);
        var days = Array.FindIndex(_dayLists, d => d.Order().SequenceEqual(h.Days.Order()));
        var dayPick = Pick([.. days < 0 ? DayChoices.Append(T.Get("hours.chosen")) : DayChoices], days < 0 ? DayChoices.Length : days, i =>
        {
            if (i < _dayLists.Length)
            {
                h.Days = [.. _dayLists[i]];
                changed();
            }
        });
        var times = Row(from, Txt(T.Get("hours.and"), TextSize.Description, false, Muted), to, dayPick);
        var mode = Math.Max(0, Array.IndexOf(_modeIds, h.Mode));
        TraySettings.Dim(times, mode > 0);
        var modePick = Pick(Modes, mode, i =>
        {
            h.Mode = _modeIds[i];
            TraySettings.Dim(times, i > 0);
            changed();
        });
        return new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.M, Children = { modePick, times } };
    }

    /// <summary>A drop-down that reports the index picked (not compared with the first value, so picking the first one again works).</summary>
    public static ComboBox Pick(string[] items, int selected, Action<int> picked)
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

    /// <summary>An HH:mm box: a time that cannot be read goes back to the saved one when the box loses focus.</summary>
    private static TextBox Time(string value, Action<string> set, Action changed)
    {
        var box = new TextBox { Text = value, Width = Widths.FieldS, PlaceholderText = "HH:mm" };
        box.LostFocus += (_, _) =>
        {
            if (TimeSpan.TryParseExact(box.Text?.Trim(), [@"hh\:mm", @"h\:mm"], CultureInfo.InvariantCulture, out var t) && t < TimeSpan.FromDays(1))
            {
                var text = t.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
                if (text != value)
                {
                    value = text;
                    set(value);
                    changed();
                }
            }

            box.Text = value;
        };
        return box;
    }
}
