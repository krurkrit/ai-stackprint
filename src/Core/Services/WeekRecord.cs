// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// What was installed or removed in the last <see cref="KeptDays"/> days, and since when each Health warning is there (<c>cache/recent-changes.json</c>, on this computer only).
/// Of a change it keeps the day, kind, name, app and path; of a warning only a hash and days. <see cref="ScanDiff"/> knows only what changed since the scan before.
/// </summary>
public sealed class WeekRecord
{
    public const int KeptDays = 14;

    /// <summary>Where warnings come from: each kind is checked at its own time, so each has its own first day.</summary>
    public const string Scan = "scan", Projects = "projects", Logs = "logs";

    /// <summary>An item that was added or removed.</summary>
    public sealed record Entry(DateOnly Day, string What, string Kind, string Name, string App, string Path);

    /// <param name="First">Null: it was there when the record began, so it is never new.</param>
    private sealed record Seen(string Source, DateOnly? First, DateOnly Last);

    private sealed record Saved(DateOnly? Since, List<string>? ProjectFolders, List<Entry>? Changes, Dictionary<string, DateOnly>? Checked, Dictionary<string, Seen>? Warnings);

    private static readonly Lock _writing = new();

    private readonly DateOnly? _since;
    private readonly List<string>? _projects;
    private readonly List<Entry> _changes;
    private readonly Dictionary<string, DateOnly> _checked;
    private readonly Dictionary<string, Seen> _warnings;

    private WeekRecord(Saved? s)
    {
        _since = s?.Since;
        _projects = s?.ProjectFolders;
        _changes = s?.Changes ?? [];
        _checked = s?.Checked ?? [];
        _warnings = s?.Warnings ?? [];
    }

    public static string File => Path.Combine(DataFolder.Cache, "recent-changes.json");

    /// <summary>A missing or unreadable file is an empty record: it begins again.</summary>
    public static WeekRecord Load(string file)
    {
        try
        {
            return new(System.IO.File.Exists(file) ? JsonSerializer.Deserialize<Saved>(System.IO.File.ReadAllText(file)) : null);
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return new(null);
        }
    }

    /// <summary>The first day changes were kept; null: none yet.</summary>
    public DateOnly? Since => _since;

    /// <summary>The first day the warnings of <paramref name="source"/> were kept; null: none yet.</summary>
    public DateOnly? CheckedSince(string source) => _checked.TryGetValue(source, out var day) ? day : null;

    /// <summary>
    /// What is different since <paramref name="from"/>, the newest first: something added and then removed (or the other way round) is left out,
    /// and so is a plugin's update, which is a new folder in place of the old one.
    /// </summary>
    public List<Entry> Changes(DateOnly from) =>
        [.. _changes.Where(c => c.Day >= from).GroupBy(c => (c.Kind, c.Name, c.App, Path: c.Kind == "Plugin" ? "" : c.Path))
            .Where(g => g.First().What == g.Last().What).Select(g => g.Last())
            .OrderByDescending(c => c.Day).ThenBy(c => c.What, StringComparer.Ordinal).ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)];

    /// <summary>The warning came on <paramref name="from"/> or later.</summary>
    public bool IsNew(HealthIssue issue, DateOnly from) => _warnings.TryGetValue(Key(issue), out var seen) && seen.First >= from;

    /// <summary>
    /// Adds what a scan found added or removed. Left out: config files, what is part of a plugin (the plugin itself is there), and what is in a project
    /// that came into the project list, or left it, since the scan before: nothing was installed there.
    /// </summary>
    public static void NoteChanges(string file, IEnumerable<Change> changes, IReadOnlyCollection<string> projects, DateOnly today) => Write(file, r =>
    {
        var moved = r._projects == null ? [] : projects.Except(r._projects).Concat(r._projects.Except(projects)).ToList();
        r._changes.RemoveAll(c => c.Day <= today.AddDays(-KeptDays));
        r._changes.AddRange(changes
            .Where(c => c.What is "Added" or "Removed" && c.Kind != "Config" && c.Plugin == null && !moved.Exists(p => ContextBudget.Inside(c.Path, p)))
            .Select(c => new Entry(today, c.What, c.Kind, c.Name, c.App, c.Path)));
        return new(r._since ?? today, [.. projects], r._changes, r._checked, r._warnings);
    });

    /// <summary>Notes the warnings found by a check of <paramref name="source"/>. All of the first check were there before: none of them is new.</summary>
    public static void NoteWarnings(string file, string source, IEnumerable<HealthIssue> issues, DateOnly today) => Write(file, r =>
    {
        var first = r._checked.TryAdd(source, today);
        foreach (var key in issues.Where(i => i.Finding.Warning).Select(Key).Distinct())
        {
            r._warnings[key] = r._warnings.TryGetValue(key, out var seen) ? seen with { Last = today } : new(source, first ? null : today, today);
        }

        foreach (var (key, _) in r._warnings.Where(w => w.Value.Source == source && w.Value.Last <= today.AddDays(-KeptDays)).ToList())
        {
            r._warnings.Remove(key);   // gone for two weeks: new if it comes back
        }

        return new(r._since, r._projects, r._changes, r._checked, r._warnings);
    });

    private static void Write(string file, Func<WeekRecord, Saved> change)
    {
        lock (_writing)
        {
            try
            {
                var text = JsonSerializer.Serialize(change(Load(file)));
                if (System.IO.File.Exists(file) && System.IO.File.ReadAllText(file) == text)
                {
                    return;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                System.IO.File.WriteAllText(file + ".tmp", text);
                System.IO.File.Move(file + ".tmp", file, true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // the next check writes it
        }
    }

    /// <summary>The same warning on another day: its numbers ("in 60 days") are not part of it. Hashed, since a hook's command can hold a secret.</summary>
    private static string Key(HealthIssue i)
    {
        var parts = new[] { i.Area, i.App, i.Subject, i.Project, i.Item?.Path, i.Hook?.File, i.Hook?.Event, i.Hook?.What, Ids(i.Finding.Text) };
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', parts))))[..16];
    }

    private static string Ids(Phrase p) => p.Id switch
    {
        Phrase.RawId => p.English,
        Phrase.SentencesId or Phrase.DotsId or Phrase.ReasonsId or Phrase.LinesId => string.Join(' ', p.Values.Select(v => v.Value).OfType<Phrase>().Select(Ids)),
        _ => p.Id
    };
}
