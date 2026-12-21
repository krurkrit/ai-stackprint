// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// An app that keeps no token counts (Cursor, Gemini CLI, Copilot): the highest percent of its limits seen each day, from the live limit readings the app
/// saves (<see cref="LimitHistory.Daily"/>, kept as many days as the usage archive). A day with no reading is empty; the tip lists each limit's high.
/// </summary>
internal static class ReadingsCard
{
    public const string Tag = "from limit readings";

    /// <param name="period">The period switch, at the left of the card's first line (on Usage › app); null on the Usage page, whose switch is above.</param>
    public static Border Build(Ctx x, AppDefinition d, ReadingDays r, int days, Control? period = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var byDay = r.Days.ToDictionary(v => v.Day);
        var bars = new List<(DateOnly Day, double[] Parts, string Tip)>();
        for (var day = today.AddDays(1 - days); day <= today; day = day.AddDays(1))
        {
            var tip = day.ToString("yyyy-MM-dd", CultureInfo.CurrentCulture) + "\n" + (byDay.TryGetValue(day, out var v)
                ? string.Join("\n", v.Windows.Select(w => $"{w.Window}: {Percent(w.Percent)}"))
                : "No reading");
            bars.Add((day, [v?.High ?? 0], tip));
        }

        var line = Txt($"Highest percent of its limits seen each day · {ReadableLog.Plural(r.Readings, "reading")} kept", TextSize.Description, false, Muted);
        var body = new StackPanel
        {
            Spacing = Space.L,
            Children = { period == null ? line : LegendRow(line, period), DayBars.Build(bars, [ChartKey(1)], percent: true) }
        };
        var actions = new List<Control> { Chip(Tag) };
        if (x.Limits?.Status(d.Id).Data?.Plan is { } plan)
        {
            actions.Add(Chip(plan));
        }

        return Section("glance", d.Name, body, [.. actions]);
    }

    private static string Percent(double p) => p.ToString("0", CultureInfo.CurrentCulture) + " %";
}
