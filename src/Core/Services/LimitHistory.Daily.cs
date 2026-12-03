// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The readings by day, for the Usage page's cards of apps that keep no token counts (Cursor, Gemini CLI, Copilot).</summary>
public sealed partial class LimitHistory
{
    /// <summary>
    /// Each app's readings from <paramref name="from"/> to <paramref name="to"/> (both days included) as the highest percent seen each day, per limit and of
    /// all its limits: for apps that keep no token counts, the Usage page shows these instead. Read from the monthly files (all the days kept, not only
    /// the last <see cref="Keep"/>); a day with no reading is left out.
    /// </summary>
    public Dictionary<string, ReadingDays> Daily(DateOnly from, DateOnly to)
    {
        var res = new Dictionary<string, (List<DateTime> Times, Dictionary<DateOnly, Dictionary<string, double>> Days)>();
        lock (_lock)
        {
            foreach (var (file, _) in Months().Where(m => DateOnly.FromDateTime(m.Month) <= to && DateOnly.FromDateTime(m.Month.AddMonths(1)) > from))
            {
                foreach (var l in Read(file))
                {
                    var day = DateOnly.FromDateTime(l.At);
                    if (day < from || day > to || l.Windows.Count == 0)
                    {
                        continue;
                    }

                    if (!res.TryGetValue(l.App, out var app))
                    {
                        res[l.App] = app = ([], []);
                    }

                    if (app.Times.Any(t => Math.Abs((t - l.At).TotalSeconds) < 1))
                    {
                        continue;   // the same reading twice (from the app's own logs and a refresh)
                    }

                    app.Times.Add(l.At);
                    if (!app.Days.TryGetValue(day, out var highs))
                    {
                        app.Days[day] = highs = [];
                    }

                    foreach (var w in l.Windows)
                    {
                        highs[w.Name] = Math.Max(highs.GetValueOrDefault(w.Name), Math.Clamp(w.UsedPercent, 0, 100));
                    }
                }
            }
        }

        return res.ToDictionary(a => a.Key, a => new ReadingDays(
            [.. a.Value.Days.OrderBy(d => d.Key).Select(d => new ReadingDay(d.Key, d.Value.Values.Max(), [.. d.Value.OrderByDescending(w => w.Value).ThenBy(w => w.Key, StringComparer.Ordinal).Select(w => (w.Key, w.Value))]))],
            a.Value.Times.Count));
    }
}
