// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

public sealed partial class UsageArchive
{
    /// <summary>
    /// What was used, as <see cref="Apply"/> does for tokens: keeps the days of <paramref name="logs"/> (while the archive is on) and adds the days the logs no longer have.
    /// A day is taken from the logs when they hold at least as many uses as the archive. Also returns the days the logs do not cover.
    /// </summary>
    public (List<ItemUse> Uses, HashSet<DateOnly> Kept) ApplyUses(string appId, List<ItemUse> logs, DateOnly from, DateTime now)
    {
        lock (_lock)
        {
            if (enabled?.Invoke() ?? true)
            {
                SaveUses(appId, logs, now);
            }

            var read = logs.GroupBy(u => u.Day).ToDictionary(g => g.Key, g => g.Sum(u => u.Count));
            var kept = (Apps().GetValueOrDefault(appId) ?? ArchiveData.Empty).Uses.Where(u => u.Day >= from).GroupBy(u => u.Day)
                .Where(g => !read.TryGetValue(g.Key, out var n) || g.Sum(u => u.Count) > n).ToDictionary(g => g.Key, g => g.ToList());
            return ([.. logs.Where(u => !kept.ContainsKey(u.Day)), .. kept.Values.SelectMany(u => u)], [.. kept.Keys]);
        }
    }

    /// <summary>Keeps the days of <paramref name="uses"/>, without ids and log files; a day with more uses in the archive stays as it is.</summary>
    private void SaveUses(string appId, IEnumerable<ItemUse> uses, DateTime now)
    {
        var apps = Apps();
        var d = apps.GetValueOrDefault(appId) ?? ArchiveData.Empty;
        var today = DateOnly.FromDateTime(now);
        var changed = PendingUses(d, uses, today);
        foreach (var (day, rows) in changed)
        {
            d.Uses.RemoveAll(u => u.Day == day);
            d.Uses.AddRange(rows);
        }

        apps[appId] = d;
        Write(apps, changed.Select(c => Month(c.Day)).Concat(Drop(apps, today)).ToHashSet());
    }

    private List<(DateOnly Day, List<ItemUse> Rows)> PendingUses(ArchiveData d, IEnumerable<ItemUse> uses, DateOnly today)
    {
        var have = d.Uses.GroupBy(u => u.Day).ToDictionary(g => g.Key, g => g.ToList());
        return [.. uses.Where(u => u.Day <= today && InRetention(u.Day, today)).GroupBy(u => u.Day).Select(g => (Day: g.Key, Rows: ItemUse.Sum(g)))
            .Where(g => !have.TryGetValue(g.Day, out var old) || (g.Rows.Sum(u => u.Count) >= old.Sum(u => u.Count) && !old.ToHashSet().SetEquals(g.Rows)))];
    }
}
