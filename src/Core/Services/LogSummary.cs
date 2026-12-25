// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>Builds <see cref="LogStats"/>. Per-file session totals (not the parsed text) are cached by path + size + time, so re-opening is instant and the cache stays tiny.</summary>
public static partial class LogSummary
{
    /// <summary>Plain-text logs are scanned for errors/warnings up to this many bytes in total.</summary>
    internal const long TextBudget = 50L << 20;

    [GeneratedRegex(@"\b(ERROR|ERR|FATAL|CRITICAL|Exception)\b|level=error|""level"":\s*""error""", RegexOptions.IgnoreCase)]
    private static partial Regex ErrorLine();
    [GeneratedRegex(@"\b(WARN|WARNING)\b|level=warn|""level"":\s*""warn", RegexOptions.IgnoreCase)]
    private static partial Regex WarnLine();

    /// <summary>Only the newest part of a session file is parsed.</summary>
    internal const int SessionBytes = 8 << 20;

    private static readonly FileMemo<SessionCounts> _counts = new("log-counts");
    private static readonly FileMemo<TextCounts> _text = new("log-text");

    /// <summary>Errors and warnings in one plain-text log.</summary>
    private sealed record TextCounts(int Errors, int Warnings);

    /// <param name="since">Only files modified, and sessions with a message, after this time; null = all.</param>
    public static LogStats Compute(IReadOnlyList<LogFile> all, DateTime? since, CancellationToken ct)
    {
        var files = all.Where(f => since == null || f.Modified >= since).ToList();
        int errors = 0, warnings = 0;
        var budget = TextBudget;
        var capped = false;
        var sessions = Sessions(files, ct).Where(s => since == null || s.End == null || s.End >= since).ToList();   // by their last message, as the session chart does
        foreach (var f in files.Where(f => LogParsers.Find(f.Format) == null).OrderByDescending(f => f.Modified))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (budget - f.Size < 0)
                {
                    capped = true;
                }
                else
                {
                    budget -= f.Size;
                    var counts = _text.GetOrAdd(f, Build, () => CountText(f));
                    errors += counts.Errors;
                    warnings += counts.Warnings;
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // skip files that vanished or are locked
        }
        _text.Flush();
        _counts.Flush();
        return new LogStats(files.Count, files.Sum(f => f.Size), files.MaxBy(f => f.Modified)?.Modified, files.MinBy(f => f.Modified)?.Modified,
            [.. files.OrderByDescending(f => f.Size).Take(3)], errors, warnings, capped,
            sessions.Count(t => t.Models.Count > 0 || t.InputTokens + t.OutputTokens > 0 || t.ToolCalls > 0),   // a file with no reply is no session, as in Usage and the session chart
            sessions.Sum(t => t.Prompts), sessions.Sum(t => t.ToolCalls), sessions.Sum(t => t.SubAgentSteps),
            sessions.Sum(t => t.InputTokens), sessions.Sum(t => t.OutputTokens),
            [.. sessions.SelectMany(t => t.Tools).GroupBy(t => t.Key).Select(g => (g.Key, g.Sum(t => t.Value))).OrderByDescending(t => t.Item2).Take(5)],
            [.. sessions.SelectMany(t => t.Models).Distinct().Order()]);
    }

    public static LogStats Compute(IReadOnlyList<LogFile> all, DateTime? since) => Compute(all, since, default);

    /// <summary>The program's own version: what a saved result was worked out by, so a new version (a changed parser) works every file out again.</summary>
    internal static readonly string Build = typeof(LogSummary).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
        .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion ?? "";

    private static TextCounts CountText(LogFile f)
    {
        int errors = 0, warnings = 0;
        foreach (var line in LogReader.Lines(f.Path, long.MaxValue))
        {
            if (ErrorLine().IsMatch(line))
            {
                errors++;
            }
            else if (WarnLine().IsMatch(line))
            {
                warnings++;
            }
        }

        return new TextCounts(errors, warnings);
    }

    /// <summary>The totals of every session file, several files at once: counting is CPU-bound and the files are independent.</summary>
    private static List<SessionCounts> Sessions(List<LogFile> files, CancellationToken ct)
    {
        var parsed = files.Select(f => (File: f, Parser: LogParsers.Find(f.Format))).Where(p => p.Parser != null).ToList();
        var totals = new SessionCounts?[parsed.Count];
        Parallel.For(0, parsed.Count, new ParallelOptions
        {
            CancellationToken = ct,
            MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 4)
        }, i =>
        {
            var (f, parser) = parsed[i];
            try
            {
                totals[i] = _counts.GetOrAdd(f, Build + "|" + f.Format, () => parser!.Count(LogReader.Utf8Lines(f.Path, SessionBytes)));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // skip files that vanished or are locked
        });
        return [.. totals.OfType<SessionCounts>()];
    }
}
