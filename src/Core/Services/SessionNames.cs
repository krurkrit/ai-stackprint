// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// The name an app's own side menu shows for a session, by log file. Claude: the desktop app's session records, else the title written
/// near the end of the log (your own before the AI's). Codex: <c>session_index.jsonl</c> beside its sessions folder. Read-only; names are
/// shown, never saved or exported. Make one per list: it looks at the records once, on the first name asked for. What a file said is kept until the file changes.
/// </summary>
public sealed class SessionNames
{
    private const long Tail = 256 << 10;
    private const int Longest = 120;

    private static readonly ConcurrentDictionary<string, (long Ticks, long Length, string? Name)> _titles = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, (long Ticks, long Length, (string Id, string Name)? Entry)> _records = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, (long Ticks, long Length, Dictionary<string, string> Names)> _indexes = new(StringComparer.Ordinal);

    private readonly Dictionary<string, Dictionary<string, string>> _codex = new(StringComparer.Ordinal);
    private Dictionary<string, string>? _desktop;

    /// <summary>The name, or null when the app gave this session none.</summary>
    public string? Of(string path)
    {
        if (!path.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var id = Path.GetFileNameWithoutExtension(path);
        if (id.StartsWith("rollout-", StringComparison.Ordinal))
        {
            return id.Length > 36 ? Codex(path).GetValueOrDefault(id[^36..]) : null;
        }

        return (_desktop ??= Desktop()).GetValueOrDefault(id) ?? Title(path);
    }

    /// <summary>The index of the Codex home the log is in (another account has its own); the last line of an id wins.</summary>
    private Dictionary<string, string> Codex(string path)
    {
        var dir = Path.GetDirectoryName(path);
        while (dir != null && Path.GetFileName(dir) is not ("sessions" or "archived_sessions"))
        {
            dir = Path.GetDirectoryName(dir);
        }

        var home = Path.GetDirectoryName(dir) ?? "";
        if (_codex.TryGetValue(home, out var names))
        {
            return names;
        }

        return _codex[home] = home.Length == 0 ? [] : Index(Path.Combine(home, "session_index.jsonl"));
    }

    private static Dictionary<string, string> Index(string path)
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var file = new FileInfo(path);
            if (!file.Exists)
            {
                return names;
            }

            if (_indexes.TryGetValue(path, out var had) && had.Ticks == file.LastWriteTimeUtc.Ticks && had.Length == file.Length)
            {
                return had.Names;
            }

            var (ticks, length) = (file.LastWriteTimeUtc.Ticks, file.Length);
            foreach (var line in LogReader.Utf8Lines(path, Tail * 16))
            {
                if (Parse(line) is { } e && e.Str("id") is { Length: > 0 } id && Clean(e.Str("thread_name")) is { } name)
                {
                    names[id] = name;
                }
            }

            _indexes[path] = (ticks, length, names);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }

        return names;
    }

    /// <summary>The Claude desktop app's records (one JSON file a session), by the id of the log. Its Store package keeps them in its own app data.</summary>
    private static Dictionary<string, string> Desktop()
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var roots = new List<string> { Path.Combine(PathUtil.SystemFolder(Environment.SpecialFolder.ApplicationData), "Claude") };
        try
        {
            var packages = Path.Combine(PathUtil.SystemFolder(Environment.SpecialFolder.LocalApplicationData), "Packages");
            if (OperatingSystem.IsWindows() && Directory.Exists(packages))
            {
                roots.AddRange(Directory.GetDirectories(packages, "Claude_*").Select(p => Path.Combine(p, "LocalCache", "Roaming", "Claude")));
            }

            foreach (var root in roots.Select(r => Path.Combine(r, "claude-code-sessions")).Where(Directory.Exists))
            {
                foreach (var file in new DirectoryInfo(root).EnumerateFiles("local_*.json", SearchOption.AllDirectories))   // the listing has each file's stamp
                {
                    if (Record(file) is { } r)
                    {
                        names[r.Id] = r.Name;
                    }
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }

        return names;
    }

    private static (string Id, string Name)? Record(FileInfo file)
    {
        if (_records.TryGetValue(file.FullName, out var had) && had.Ticks == file.LastWriteTimeUtc.Ticks && had.Length == file.Length)
        {
            return had.Entry;
        }

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(file.FullName));
            (string, string)? entry = doc.RootElement.Str("cliSessionId") is { Length: > 0 } id && Clean(doc.RootElement.Str("title")) is { } name ? (id, name) : null;
            _records[file.FullName] = (file.LastWriteTimeUtc.Ticks, file.Length, entry);
            return entry;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;   // one bad record: the others still name theirs
        }
    }

    /// <summary>The title lines of a Claude log, repeated near its end; kept until the file changes.</summary>
    private static string? Title(string path)
    {
        try
        {
            var file = new FileInfo(path);
            if (!file.Exists)
            {
                return null;
            }

            if (_titles.TryGetValue(path, out var had) && had.Ticks == file.LastWriteTimeUtc.Ticks && had.Length == file.Length)
            {
                return had.Name;
            }

            string? own = null, ai = null;
            foreach (var line in LogReader.Utf8Lines(path, Tail))
            {
                if (line.Span.IndexOf("-title\""u8) < 0 || Parse(line) is not { } e)
                {
                    continue;
                }

                if (e.Is("type", "custom-title"))
                {
                    own = Clean(e.Str("customTitle")) ?? own;
                }
                else if (e.Is("type", "ai-title"))
                {
                    ai = Clean(e.Str("aiTitle")) ?? ai;
                }
            }

            _titles[path] = (file.LastWriteTimeUtc.Ticks, file.Length, own ?? ai);
            return own ?? ai;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static JsonElement? Parse(ReadOnlyMemory<byte> line)
    {
        try
        {
            using var doc = JsonDocument.Parse(line);
            return doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;   // the first line of a tail is often half a record
        }
    }

    /// <summary>One line, not endless; null for an empty one.</summary>
    private static string? Clean(string name)
    {
        var text = new StringBuilder();
        foreach (var word in name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            text.Append(text.Length > 0 ? " " : "").Append(word);
        }

        return text.Length == 0 ? null : LogParsers.Cut(text.ToString(), Longest);
    }
}
