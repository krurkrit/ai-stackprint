// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// The skills the "skills" command-line tool (npm package <c>skills</c>) installed for this user, from its lock file: <c>~/.agents/.skill-lock.json</c>, or
/// <c>skills/.skill-lock.json</c> under <c>XDG_STATE_HOME</c>. The skills are in <c>~/.agents/skills</c>; apps' own folders hold links to them. Read-only.
/// </summary>
public sealed class SkillsLock
{
    private static readonly StringComparer _paths = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    private readonly Dictionary<string, ToolSkill> _byFolder = new(_paths);

    /// <summary>The lock file read, as shown; null when there is none.</summary>
    public string? File { get; private init; }

    public IEnumerable<ToolSkill> Skills => _byFolder.Values;

    /// <param name="stateHome">The value of XDG_STATE_HOME.</param>
    public static SkillsLock Read(string home, string? stateHome)
    {
        var agents = Path.Combine(home, ".agents");
        var file = string.IsNullOrEmpty(stateHome) ? Path.Combine(agents, ".skill-lock.json") : Path.Combine(stateHome, "skills", ".skill-lock.json");
        try
        {
            using var doc = JsonDocument.Parse(System.IO.File.ReadAllText(file));
            var res = new SkillsLock { File = file };
            if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("skills", out var skills) && skills.ValueKind == JsonValueKind.Object)
            {
                foreach (var s in skills.EnumerateObject().Where(s => s.Value.ValueKind == JsonValueKind.Object && s.Name.IndexOfAny(['/', '\\', ':']) < 0 && s.Name is not ("" or "." or "..")))
                {
                    var folder = Path.Combine(agents, "skills", s.Name);
                    res._byFolder[folder] = One(s.Name, folder, s.Value);
                }
            }

            return res;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    /// <summary>This user's lock file. XDG_STATE_HOME belongs to the real home folder, so it does not count while another one is used (tests).</summary>
    public static SkillsLock Read() => Read(PathUtil.Home,
        _paths.Equals(PathUtil.Home, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)) ? Environment.GetEnvironmentVariable("XDG_STATE_HOME") : null);

    /// <summary>The skill a folder holds: the tool's own folder, or an app's link to it. A copy in an app's folder is not known to be the tool's.</summary>
    public ToolSkill? Find(string folder)
    {
        if (_byFolder.Count == 0)
        {
            return null;
        }

        if (_byFolder.TryGetValue(folder, out var found))
        {
            return found;
        }

        try
        {
            return Directory.ResolveLinkTarget(folder, true) is { } target ? _byFolder.GetValueOrDefault(target.FullName.TrimEnd('/', '\\')) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static ToolSkill One(string name, string folder, JsonElement e)
    {
        string? Str(string key) => e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s ? s : null;
        DateTime? Time(string key) => DateTime.TryParse(Str(key), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var t) ? t : null;
        var url = Str("sourceUrl");
        var github = Str("sourceType") == "github" && (url == null || url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase) || url.StartsWith("git@github.com:", StringComparison.OrdinalIgnoreCase));
        var path = Str("skillPath")?.Replace('\\', '/');
        var there = path == null ? null : path.EndsWith("SKILL.md", StringComparison.OrdinalIgnoreCase) ? path[..^"SKILL.md".Length].Trim('/') : path.Trim('/');
        var hash = Str("skillFolderHash") is { Length: 40 } h && h.All(Uri.IsHexDigit) ? h.ToLowerInvariant() : null;
        return new(name, folder, WithoutUser(Str("source") ?? url ?? "source not recorded"), github, Str("ref"), there, hash, Time("installedAt"), Time("updatedAt")) { Copies = Str("installMode") == "copy" };
    }

    private static string WithoutUser(string source) =>
        Uri.TryCreate(source, UriKind.Absolute, out var u) && u.Host.Length > 0 ? u.Host + u.AbsolutePath.TrimEnd('/') : source;
}
