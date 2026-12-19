// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Claude Code's <c>cleanupPeriodDays</c>: it deletes its session files older than that many days (30 by default; a whole number, at least 1). A Health row in Config files says so
/// (a guideline) and offers to keep them 90 days: <see cref="Prepare"/> reads the user's settings.json again at the click and <see cref="Apply"/> sets the key through
/// <see cref="ConfigEditor"/> (backup first, refused if the file changed) or creates the file. A value in the organization's managed settings wins, so then the row has no fix.
/// The files come from apps.json, as in <see cref="ClaudeSettings"/>. Project-level values, <c>CLAUDE_CONFIG_DIR</c> and desktop sessions (<c>desktopSessionCleanupPeriodDays</c>) are not looked at.
/// </summary>
public static class CleanupPeriod
{
    public const string Key = "cleanupPeriodDays", Fix = "cleanupPeriodDays", App = "claude-code";
    public const int Default = 30, Target = 90;

    /// <summary>What the files hold now: null where the key is not set. <see cref="Days"/> is what Claude Code goes by.</summary>
    public sealed record State(string UserPath, int? User, string? ManagedPath, int? Managed, string? Sessions)
    {
        public int Days => Managed ?? User ?? Default;
    }

    /// <summary>What Set to 90 days changes: the user's file as read at the click (no text: it does not exist yet, so it is created) and the size of the session logs now.</summary>
    public sealed record Change(string Path, string? Text, ConfigEditor.Stamp? Stamp, int? From, long SessionBytes)
    {
        public int Days => From ?? Default;
    }

    /// <summary>
    /// The state, or null when there is nothing safe to say: Claude Code is not in apps.json, or a file sets the key to something other than a whole number of at least 1 day
    /// (Claude Code rejects it, and what it does then is not documented), or a settings file is not a JSON object.
    /// </summary>
    public static State? Read(IEnumerable<AppDefinition> defs, string home)
    {
        if (defs.FirstOrDefault(d => d.Id == App) is not { } def || def.Configs.FirstOrDefault(c => c.Kind == "settings" && c.Level == "User") is not { } user)
        {
            return null;
        }

        string? managedPath = null;
        int? managed = null;
        foreach (var path in def.Configs.Where(c => c.Kind == "settings" && c.Level == "System" && PathUtil.OsMatches(c.Os)).Select(c => Resolve(c.Path, home)).Where(File.Exists))
        {
            switch (ValueIn(ContextBudget.ReadText(path)))
            {
                case (true, null):
                    return null;
                case (true, { } days) when managed == null:
                    (managedPath, managed) = (path, days);
                    break;
            }
        }

        var userPath = Resolve(user.Path, home);
        var (set, mine) = File.Exists(userPath) ? ValueIn(ContextBudget.ReadText(userPath)) : (false, null);
        if (set && mine == null && managed == null)
        {
            return null;
        }

        var sessions = def.Logs.FirstOrDefault(l => l.Format == "claude-session" && PathUtil.OsMatches(l.Os)) is { } log ? Resolve(log.Path, home) : null;
        return new(userPath, mine, managedPath, managed, sessions);
    }

    /// <summary>
    /// The Health row while Claude Code keeps its files under 90 days, else null. <paramref name="found"/>: the scan found Claude Code; <paramref name="archiveDays"/>: the days
    /// the usage archive keeps (<see cref="UsageArchive.Days"/>), 0 while it is off.
    /// </summary>
    public static HealthIssue? ForHealth(IEnumerable<AppDefinition> defs, IEnumerable<Item> items, string home, bool found, int archiveDays)
    {
        if (!found || Read(defs, home) is not { Days: < Target } s)
        {
            return null;
        }

        var tail = archiveDays == 0 ? ", so Usage has nothing older (the usage archive is off)."
            : archiveDays <= s.Days ? $", so Usage has nothing older (the usage archive keeps {DaysText(archiveDays)})."
            : ", so Usage keeps only the counts of older days.";
        var text = s.Managed is { } m ? $"Your organization's managed settings make Claude Code delete its session files after {DaysText(m)}{tail}"
            : s.User is { } u ? $"Claude Code deletes its session files after {DaysText(u)} ({Key}: {u}){tail}"
            : $"Claude Code deletes its session files after {DaysText(Default)} ({Key} is not set){tail}";
        var path = s.ManagedPath ?? s.UserPath;
        var item = items.FirstOrDefault(i => i.Kind == "Config" && i.App == App && SamePath(i.Path, path));
        return new HealthIssue("Config files", Path.GetFileName(path), App, new Finding(text, false), item) { Fix = s.Managed == null ? Fix : null };
    }

    /// <summary>Reads the user's file again for the confirm, and what the session logs take now (a walk of their folder: call it off the UI thread). Null when there is nothing to change any more.</summary>
    public static Change? Prepare(IEnumerable<AppDefinition> defs, string home)
    {
        if (Read(defs, home) is not { Managed: null, Days: < Target } s)
        {
            return null;
        }

        var bytes = s.Sessions is { } dir ? FolderBytes(dir) : 0;
        if (!File.Exists(s.UserPath))
        {
            return new(s.UserPath, null, null, null, bytes);
        }

        if (!ConfigEditor.CanEdit(s.UserPath))
        {
            throw new IOException($"{Path.GetFileName(s.UserPath)} is larger than 2 MB: open it on Claude Code's page to change it.");
        }

        var (text, stamp) = ConfigEditor.Read(s.UserPath);
        var (set, days) = ValueIn(text);   // the text the change is made on, not the one Read saw a moment ago
        return set && days is null or >= Target ? null : new(s.UserPath, text, stamp, days, bytes);
    }

    /// <summary>Sets the key to 90 in the text <see cref="Prepare"/> read (backup first, refused when the file changed since) or creates the file with only that key. The backup's path, or null for a new file.</summary>
    public static string? Apply(Change c)
    {
        var target = Target.ToString(CultureInfo.InvariantCulture);
        var note = new ChangeNote("Claude Code", Path.GetFileName(c.Path), $"{Key} set to {target} (Health › Set to 90 days)");
        if (c.Text == null)
        {
            ConfigEditor.Create(c.Path, $"{{\n  \"{Key}\": {target}\n}}\n", note);
            return null;
        }

        return ConfigEditor.Save(c.Path, JsonTextEdit.SetTopLevel(c.Text, Key, target), c.Stamp!, note);
    }

    /// <summary>"1 day", "30 days".</summary>
    public static string DaysText(int n) => n == 1 ? "1 day" : $"{n} days";

    /// <summary>The key in a settings file's text: (false, null) when it is not there; (true, days) for a whole number of at least 1; (true, null) for any other value, or text that is not a JSON object.</summary>
    internal static (bool Set, int? Days) ValueIn(string text)
    {
        try
        {
            using var doc = JsonDocument.Parse(text, ConfigJson.Jsonc);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return (true, null);
            }

            JsonElement v = default;
            foreach (var p in doc.RootElement.EnumerateObject().Where(p => p.Name == Key))
            {
                v = p.Value;   // the last one wins, as in Claude Code's parser
            }

            return v.ValueKind == JsonValueKind.Undefined ? (false, null) : (true, v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var d) && d >= 1 ? d : null);
        }
        catch (JsonException) { return (true, null); }
    }

    private static string Resolve(string path, string home) =>
        path.StartsWith("~/", StringComparison.Ordinal) ? Path.Combine(home, path[2..].Replace('/', Path.DirectorySeparatorChar)) : PathUtil.Expand(path);

    private static bool SamePath(string a, string b) =>
        string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);

    private static long FolderBytes(string dir)
    {
        if (!Directory.Exists(dir))
        {
            return 0;
        }

        try
        {
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
            return new DirectoryInfo(dir).EnumerateFiles("*", options).Sum(f => f.Length);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return 0; }   // the confirm then leaves the size out
    }
}
