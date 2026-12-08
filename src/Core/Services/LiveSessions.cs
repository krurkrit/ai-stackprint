// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// The sessions of an app whose log changed in the last <see cref="Recent"/>, with how full the context of their last reply was. Read-only; only the end
/// of each log is read.
/// </summary>
public static class LiveSessions
{
    public static readonly TimeSpan Recent = TimeSpan.FromMinutes(15);
    private const int Most = 8;
    private const long Tail = 2 << 20;

    public static List<LiveSession> Find(IEnumerable<LogFile> files, DateTime now, ModelTable? table = null) =>
        [.. files.Where(f => now - f.Modified <= Recent && LogParsers.Find(f.Format) != null)
            .OrderByDescending(f => f.Modified)
            .Select(f => Read(f, table))
            .OfType<LiveSession>()
            .Take(Most)];

    /// <summary>The last reply of the session itself (a sub-agent has a context of its own); null when the end of the log has none.</summary>
    private static LiveSession? Read(LogFile f, ModelTable? table)
    {
        try
        {
            var last = LogParsers.Find(f.Format)!.Usage(LogReader.Utf8Lines(f.Path, Tail)).LastOrDefault(e => !e.SubAgent);
            return last == null ? null : new(f.Path, last.Project, last.Model, last.RequestInput, ModelCatalog.Info(last.Model, table)?.ContextWindow, f.Modified);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
