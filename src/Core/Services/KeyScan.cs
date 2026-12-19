// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Keys and sign-in: for each app, from its <see cref="AppDefinition.Keys"/>, whether a credential is set and where (an environment variable, an export
/// line in a shell profile, a settings, .env or config file, a sign-in file), never the value: a value is only looked at to tell a key written in a file
/// from a reference to one, and is not kept. A keychain or an app's own storage is named, never opened. Read-only; no network.
/// The environment lookup and the home folder are passed in, so a test never reads the real ones.
/// </summary>
public sealed partial class KeyScan(string home, Func<string, EnvironmentVariableTarget, bool> isSet, bool windows)
{
    public const string SignedIn = "Signed in", Set = "Set", SetTwice = "Set twice", PlainText = "Plain text", NotRead = "Not read", NotSet = "Not set";
    /// <summary>The states in the order the Now filter lists them.</summary>
    public static readonly string[] States = [SignedIn, Set, SetTwice, PlainText, NotRead, NotSet];
    /// <summary>How an app signs in, in the order the How filter lists them, with the words shown for each.</summary>
    public static readonly (string Id, string Label)[] Hows = [("subscription", "Sign-in"), ("key", "API key"), ("cloud", "Cloud provider"), ("store", "Kept by the app")];

    private readonly Dictionary<string, string[]> _lines = [];

    /// <summary>This computer: the real environment and home folder.</summary>
    public static KeyScan ForThisComputer() =>
        new(PathUtil.Home, (name, target) => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(name, target)), OperatingSystem.IsWindows());

    public static string HowLabel(string how) => Hows.FirstOrDefault(h => h.Id == how).Label ?? how;

    public List<KeyRow> Rows(IEnumerable<AppDefinition> apps) => [.. apps.SelectMany(Rows)];

    /// <summary>
    /// One row per way the app signs in that was found, plus the ones kept where they are not read; an app with nothing found gets one Not set row.
    /// A key found beside a sign-in carries the app's documented word on which one it uses (<see cref="KeySource.Overrides"/>).
    /// </summary>
    public List<KeyRow> Rows(AppDefinition app)
    {
        var groups = app.Keys.Where(s => PathUtil.OsMatches(s.Os)).GroupBy(s => (s.How, s.Label))
            .Select(g => (g.Key.How, g.Key.Label, Sources: g.ToList(), Found: g.SelectMany(Find).DistinctBy(f => (f.Name, f.Path, f.Where)).ToList()))
            .ToList();
        if (groups.Count == 0)
        {
            return [];
        }

        var signedIn = groups.Any(g => g.How == "subscription" && g.Found.Count > 0);
        var rows = new List<KeyRow>();
        foreach (var (how, label, sources, found) in groups)
        {
            if (how == "store")
            {
                rows.Add(new(app.Id, how, label, [], NotRead, sources.Select(s => s.Missing).FirstOrDefault(m => m != null), false));
                continue;
            }

            if (found.Count == 0)
            {
                continue;
            }

            var plain = found.Any(f => f.PlainText);
            var twice = found.Count > 1;
            var overrides = how != "subscription" && signedIn ? sources.Select(s => s.Overrides).FirstOrDefault(o => o != null) : null;
            var now = plain ? PlainText : twice ? SetTwice : how == "subscription" ? SignedIn : Set;
            var note = overrides ?? (plain ? "Written in plain text in a file." : twice ? $"Set in {found.Count} places." : null);
            rows.Add(new(app.Id, how, label, found, now, note, plain || twice || overrides != null));
        }

        if (rows.Count == 0)
        {
            var first = groups[0];
            rows.Add(new(app.Id, first.How, first.Label, [], NotSet, groups.SelectMany(g => g.Sources).Select(s => s.Missing).FirstOrDefault(m => m != null), false));
        }

        return rows;
    }

    private IEnumerable<KeyFinding> Find(KeySource s) => s.Kind switch
    {
        "env" => s.Names.SelectMany(Env),
        "file" => s.Path != null && File.Exists(Expand(s.Path)) ? [new KeyFinding(Path.GetFileName(Expand(s.Path)), Expand(s.Path), 0, "Sign-in file", false)] : [],
        "json" => Json(s),
        "dotenv" => Lines(s, ".env file", n => $@"^\s*(export\s+)?{n}\s*=\s*\S"),
        "yaml" => Lines(s, "Config file", n => $@"^{n}\s*:"),
        _ => []
    };

    /// <summary>A variable: as a Windows user or system variable, else only in the environment this app started with; and each export line in a shell profile.</summary>
    private IEnumerable<KeyFinding> Env(string name)
    {
        if (windows && isSet(name, EnvironmentVariableTarget.User))
        {
            yield return new(name, null, 0, "Windows user variable", false);
        }
        else if (windows && isSet(name, EnvironmentVariableTarget.Machine))
        {
            yield return new(name, null, 0, "Windows system variable", false);
        }
        else if (isSet(name, EnvironmentVariableTarget.Process))
        {
            yield return new(name, null, 0, windows ? "Set where AI Stackprint started" : "Environment variable", false);
        }

        foreach (var profile in Profiles())
        {
            var line = FirstLine(profile, $@"^\s*(export\s+{System.Text.RegularExpressions.Regex.Escape(name)}=|\$env:{System.Text.RegularExpressions.Regex.Escape(name)}\s*=)");
            if (line > 0)
            {
                yield return new(name, profile, line, "Shell profile", false);
            }
        }
    }

    private string Expand(string path) =>
        path == "~" || path.StartsWith("~/") || path.StartsWith("~\\")
            ? Path.Combine(home, path[1..].TrimStart('/', '\\')).Replace('/', Path.DirectorySeparatorChar)
            : Environment.ExpandEnvironmentVariables(path).Replace('/', Path.DirectorySeparatorChar);
}
