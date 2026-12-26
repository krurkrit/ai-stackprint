// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// The daily check of apps, plugins and skills for newer versions: runs the sources whose host the user allowed (a source with no host reads only this computer),
/// at most once a day, and keeps the result in cache/updates.json. A source that fails keeps its last good result; a source whose host is no longer allowed is dropped.
/// Nothing is installed here, and nothing about the user is sent: the sources name packages only.
/// </summary>
public static class UpdateChecker
{
    internal const int CurrentFormat = 2;

    /// <summary>The HTTP client the sources use. Tests give it one that answers from a function, so no request leaves the machine.</summary>
    internal static HttpClient Http { get; set; } = new() { Timeout = TimeSpan.FromSeconds(10) };

    public static string File => Path.Combine(DataFolder.Cache, "updates.json");

    private sealed record Saved(int Format, DateTime? CheckedUtc, Dictionary<string, SourceResult>? Sources);

    /// <summary>The automatic check is due (the same rule as the release check: at most once a day).</summary>
    public static bool Due(UpdateReport report, DateTime nowUtc) => UpdateCheck.Due(report.CheckedUtc, nowUtc);

    /// <summary>The saved report; empty when there is none or it cannot be read (the next check makes it).</summary>
    public static UpdateReport Load(string? file = null)
    {
        try
        {
            var saved = JsonSerializer.Deserialize<Saved>(System.IO.File.ReadAllText(file ?? File));
            return saved is { Sources: { } sources } && saved.Format == CurrentFormat ? new(saved.CheckedUtc, sources) : UpdateReport.Empty;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return UpdateReport.Empty;
        }
    }

    /// <summary>Runs the allowed sources and saves the report. Never throws for network or data problems: they are each source's message.</summary>
    /// <param name="hosts">The hosts the user allowed (Settings › Updates).</param>
    public static async Task<UpdateReport> RunAsync(IEnumerable<IUpdateSource> sources, IReadOnlySet<string> hosts, UpdateContext context, UpdateReport last, DateTime nowUtc, string? file, CancellationToken ct)
    {
        var res = new Dictionary<string, SourceResult>();
        foreach (var s in sources)
        {
            if (s.Host != null && !hosts.Contains(s.Host))
            {
                continue;   // not allowed (or no longer): nothing asked, nothing kept
            }

            last.Sources.TryGetValue(s.Id, out var before);
            try
            {
                var items = (await s.CheckAsync(context, ct).ConfigureAwait(false)).ToList();
                var n = items.Count(i => i.Available);
                res[s.Id] = new(nowUtc, true, n == 0 ? Phrase.Of("update.upToDate") : Phrase.Of("update.found", ("count", n)), items);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                res[s.Id] = Failed(before, nowUtc, Phrase.Of("update.host.late", ("host", s.Host ?? "")));
            }
            catch (Exception e) when (e is HttpRequestException or JsonException or IOException or UnauthorizedAccessException)
            {
                res[s.Id] = Failed(before, nowUtc, e switch
                {
                    SaidException said => said.Said,
                    HttpRequestException => Phrase.Of("update.host.unreachable", ("host", s.Host ?? ""), ("error", e.Message)),
                    _ => Phrase.Of("update.unreadable", ("error", e.Message))
                });
            }
        }

        var report = new UpdateReport(nowUtc, res);
        Save(report, file);
        return report;
    }

    public static Task<UpdateReport> RunAsync(IReadOnlySet<string> hosts, IReadOnlyList<AppDefinition> defs, IReadOnlyList<Item> items, UpdateReport last, CancellationToken ct) =>
        RunAsync(UpdateSources.All, hosts, new(defs, items, Http, PathUtil.Home), last, DateTime.UtcNow, null, ct);

    /// <summary>The last good items stay, marked as not refreshed.</summary>
    private static SourceResult Failed(SourceResult? before, DateTime nowUtc, Phrase message) => new(before?.CheckedUtc ?? nowUtc, false, Phrase.Sentences(message, Phrase.Of("update.kept")), before?.Items ?? []);

    private static void Save(UpdateReport report, string? file)
    {
        var path = file ?? File;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            var tmp = path + ".tmp";
            System.IO.File.WriteAllText(tmp, JsonSerializer.Serialize(new Saved(CurrentFormat, report.CheckedUtc, report.Sources)));
            System.IO.File.Move(tmp, path, true);   // a run that stops mid-write leaves the old report, not half a file
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // only a repeated check next start
    }
}
