// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Reads what was used (<see cref="ItemUse"/>) from an app's session logs. Apart from <see cref="UsageStats"/>, which reads only the end of a long file: a skill is
/// loaded near the start of a session, so the whole file is read. Once: the uses of a file are kept with its size, and of a file that grew only the new part is read.
/// </summary>
public static class ItemUseReader
{
    /// <summary>The most days a page shows.</summary>
    public const int Days = 90;

    private const long Overlap = 4L << 20;   // read again before the old end: a line half written then, and what was added since the file was listed (ids drop what is read twice)

    private sealed record FileUses(string Project, DateTime HooksTo, List<ItemUse> Uses);

    private static readonly FileMemo<FileUses> _files = new("item-uses");

    /// <summary>The app's logs say what was used.</summary>
    public static bool Supports(AppDefinition d) => d.Logs.Any(l => LogParsers.Find(l.Format) is { UseKinds.Count: > 0 });

    /// <summary>The uses of the last <see cref="Days"/> days; days the app deleted come from <paramref name="archive"/>, which also keeps what was read.</summary>
    public static ItemUses Read(AppDefinition d, IReadOnlyList<string> projects, UsageArchive? archive, DateTime now, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(now);
        var first = today.AddDays(1 - Days);
        var files = LogReader.Find(d, projects, false, int.MaxValue).Where(f => LogParsers.Find(f.Format) is { UseKinds.Count: > 0 }).ToList();
        var uses = new List<ItemUse>();
        foreach (var f in files.Where(f => DateOnly.FromDateTime(f.Modified) >= first))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                uses.AddRange(Of(f, LogParsers.Find(f.Format)!).Uses.Where(u => u.Day >= first && u.Day <= today).Select(u => u with { Session = f.Path }));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // vanished or locked
        }

        // a continued session has the old lines again: each call once, and of a group of hook runs the larger count
        uses = [.. uses.Where(u => u.Id == ""), .. uses.Where(u => u.Id != "").GroupBy(u => u.Id).Select(g => g.MaxBy(u => u.Count)!)];
        _files.Flush();
        if (files.Count > 0)
        {
            // An app deletes its oldest logs first (by the time of their last line): from the oldest one left on, all are here
            var oldest = DateOnly.FromDateTime(files.Min(f => f.Modified));
            for (var day = oldest > first ? oldest : first; day <= today; day = day.AddDays(1))
            {
                uses.Add(ItemUse.Counted(day));
            }
        }

        var (all, kept) = archive?.ApplyUses(d.Id, uses, first, now) ?? (uses, new HashSet<DateOnly>());
        return new([.. all.Where(u => u.Kind != "")], CountedFrom(all, first, today), kept, d.Logs.Any(l => LogParsers.Find(l.Format) is { EstimatesUses: true }))
        {
            Kinds = d.Logs.SelectMany(l => LogParsers.Find(l.Format)?.UseKinds ?? new HashSet<string>()).ToHashSet()
        };
    }

    /// <summary>The first day of the unbroken run of counted days that ends today.</summary>
    private static DateOnly? CountedFrom(IEnumerable<ItemUse> uses, DateOnly first, DateOnly today)
    {
        var counted = uses.Where(u => u.Kind == "").Select(u => u.Day).ToHashSet();
        DateOnly? from = null;
        for (var day = today; day >= first && counted.Contains(day); day = day.AddDays(-1))
        {
            from = day;
        }

        return from;
    }

    private static FileUses Of(LogFile f, ILogParser parser)
    {
        const string Rules = "uses3|";   // another number: every file is read again
        var older = _files.Older(f, Rules + f.Format);
        return _files.GetOrAdd(f, Rules + f.Format, () =>
        {
            var at = new UseCursor { Project = older?.Value.Project ?? "", HooksTo = older?.Value.HooksTo ?? default };
            var added = parser.Uses(LogReader.Utf8Lines(f.Path, older is { } o ? f.Size - o.Size + Overlap : long.MaxValue), at);
            var all = (older?.Value.Uses ?? []).Concat(added).GroupBy(u => u.Id).Select(g => g.First().Kind is ItemUse.Hook or ItemUse.HookFailed ? g.First() with { Count = g.Sum(u => u.Count), Time = UseTime.Sum(g.Select(u => u.Time)) } : g.First());
            return new(at.Project, at.HooksTo, [.. all]);
        });
    }
}
