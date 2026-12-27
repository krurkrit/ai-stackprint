// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;
using System.Text.Json;

namespace AiStackprint.Services;

public sealed partial class UsageArchive
{
    /// <summary>Writes the month files in <paramref name="months"/> from memory (a month with no rows left is deleted).</summary>
    private void Write(Dictionary<string, ArchiveData> apps, HashSet<string> months)
    {
        if (months.Count == 0)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(folder);
            foreach (var month in months)
            {
                var text = new StringBuilder();
                foreach (var (app, d) in apps.OrderBy(a => a.Key, StringComparer.Ordinal))
                {
                    Append(text, "b", app, d.Buckets.Where(b => Month(b.Day) == month).OrderBy(b => b.Day).ThenBy(b => b.Model, StringComparer.Ordinal));
                    Append(text, "h", app, d.Hours.Where(h => Month(h.Day) == month).OrderBy(h => h.Day).ThenBy(h => h.Hour));
                    Append(text, "s", app, d.Spans.Where(s => Month(DateOnly.FromDateTime(s.Start)) == month).OrderBy(s => s.Start));
                    Append(text, "u", app, d.Uses.Where(u => Month(u.Day) == month).OrderBy(u => u.Day).ThenBy(u => u.Name, StringComparer.Ordinal));
                }

                var file = Path.Combine(folder, month + ".jsonl");
                if (text.Length == 0)
                {
                    File.Delete(file);
                    continue;
                }

                var temp = file + ".tmp";
                File.WriteAllText(temp, text.ToString());
                File.Move(temp, file, true);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // kept for this run only
    }

    private static void Append<T>(StringBuilder text, string kind, string app, IEnumerable<T> rows)
    {
        foreach (var r in rows)
        {
            text.Append(JsonSerializer.Serialize(new Line<T>(kind, app, r), _json)).Append('\n');
        }
    }

    /// <summary>
    /// The logs' usage with the archive's days added: for each day the source with more replies is used (the logs on a tie), so a day the tool
    /// deleted part of keeps its archived rows and nothing is counted twice. <see cref="UsageResult.Archived"/> lists the days that came from the archive.
    /// </summary>
    public static UsageResult Merge(UsageResult logs, ArchiveData archive)
    {
        var fromLogs = logs.Buckets.GroupBy(b => b.Day).ToDictionary(g => g.Key, g => g.Sum(b => b.Messages));
        var archived = archive.Buckets.GroupBy(b => b.Day).Where(g => g.Sum(b => b.Messages) > fromLogs.GetValueOrDefault(g.Key)).Select(g => g.Key).ToHashSet();
        if (archived.Count == 0)
        {
            return logs;
        }

        var buckets = logs.Buckets.Where(b => !archived.Contains(b.Day)).Concat(archive.Buckets.Where(b => archived.Contains(b.Day))).OrderBy(b => b.Day).ToList();
        var hours = (logs.Hours ?? []).Where(h => !archived.Contains(h.Day)).Concat(archive.Hours.Where(h => archived.Contains(h.Day))).ToList();
        var spans = (logs.Spans ?? []).Where(s => !archived.Contains(DateOnly.FromDateTime(s.Start))).Concat(archive.Spans.Where(s => archived.Contains(DateOnly.FromDateTime(s.Start)))).ToList();
        return logs with { Buckets = buckets, Hours = hours, Spans = spans, Archived = archived };
    }

    /// <summary>
    /// What an app's usage read shows: keeps the days of <paramref name="logs"/> in the archive (while it is on) and returns them with the archive's
    /// older days added from <paramref name="since"/> on (<see cref="Merge"/>). A read of one account's logs only should not be passed here.
    /// </summary>
    public UsageResult Apply(string appId, UsageResult logs, DateTime since, DateTime? now = null)
    {
        if (enabled?.Invoke() ?? true)
        {
            Save(appId, logs, now);
        }

        return Merge(logs, Read(appId, since == DateTime.MinValue ? DateOnly.MinValue : DateOnly.FromDateTime(since), DateOnly.MaxValue));
    }
}
