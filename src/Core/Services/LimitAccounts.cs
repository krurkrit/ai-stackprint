// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// More accounts of one app. Each is shown as an app of its own with id "claude@work", so limits, history, alerts, usage and the widget need nothing more.
/// Its skills, config files, plugins and logs are the app's own paths, read in the account's folder instead (<see cref="AppHome"/>).
/// </summary>
public static class LimitAccounts
{
    public static string Id(LimitAccount a) => a.App + "@" + a.Name;

    /// <summary>The app an id belongs to: "claude" for "claude@work", any other id as it is.</summary>
    public static string AppOf(string id) => id.IndexOf('@') is > 0 and var at ? id[..at] : id;

    public static IEnumerable<AppDefinition> Definitions(IEnumerable<AppDefinition> defs, Settings s)
    {
        if (s.LimitAccounts.Count == 0)
        {
            yield break;
        }

        var all = defs.ToList();
        foreach (var a in s.LimitAccounts)
        {
            if (all.Find(d => d.Id == a.App) is { Limits: not null } d)
            {
                yield return Definition(d, a);
            }
        }
    }

    /// <summary>The apps and, after them, the accounts of these apps.</summary>
    public static List<AppDefinition> With(IReadOnlyList<AppDefinition> defs, Settings s) => [.. defs, .. Definitions(defs, s)];

    private static AppDefinition Definition(AppDefinition d, LimitAccount a)
    {
        var def = new AppDefinition
        {
            Id = Id(a),
            Name = $"{d.Name} · {a.Shown}",
            Category = d.Category,
            Logo = d.Logo,
            Limits = d.Limits,
            Home = d.Home,
            Resume = d.Resume,
            AccountOf = d.Id,
            AccountFolder = a.Folder,
            AccountName = a.Shown
        };
        if (d.Home is not { } home)
        {
            return def;
        }

        string? In(string path) => Moved(path, home, a.Folder);
        def.PluginFormat = d.PluginFormat;
        def.PluginManifest = d.PluginManifest is { } manifest ? In(manifest) : null;
        foreach (var k in d.Skills)
        {
            if (In(k.Path) is { } path)
            {
                def.Skills.Add(new() { Path = path, Level = k.Level, Label = k.Label, Os = k.Os, Layout = k.Layout, Depth = k.Depth, Bundled = k.Bundled });
            }
        }

        foreach (var c in d.Configs)
        {
            if (In(c.Path) is { } path)
            {
                def.Configs.Add(new() { Path = path, Level = c.Level, Kind = c.Kind, Label = c.Label, Os = c.Os, AppWritten = c.AppWritten });
            }
        }

        foreach (var (from, to) in new[] { (d.Commands, def.Commands), (d.Agents, def.Agents) })
        {
            foreach (var p in from)
            {
                if (In(p.Path) is { } path)
                {
                    to.Add(Copy(p, path));
                }
            }
        }

        foreach (var p in d.Plugins)
        {
            if (In(p.Path) is { } path)
            {
                def.Plugins.Add(Copy(p, path));
            }
        }

        foreach (var l in a.Usage ? d.Logs : [])
        {
            if (In(l.Path) is { } path)
            {
                def.Logs.Add(new() { Path = path, Pattern = l.Pattern, Depth = l.Depth, Label = l.Label, Level = l.Level, Os = l.Os, Format = l.Format });
            }
        }

        return def;
    }

    private static PartSource Copy(PartSource p, string path) => new() { Path = path, Level = p.Level, Pattern = p.Pattern, Depth = p.Depth, Os = p.Os, Label = p.Label };

    private static PluginSource Copy(PluginSource p, string path) => new() { Format = p.Format, Path = path, Level = p.Level, Os = p.Os, Label = p.Label, Manifests = p.Manifests, Depth = p.Depth };

    /// <summary>A path of the app in another account's folder; null when it does not move with it (a project's file, a managed or shared folder).</summary>
    internal static string? Moved(string path, AppHome home, string folder)
    {
        if (home.Files.Contains(path))
        {
            return Path.Combine(folder, Path.GetFileName(path));
        }

        return path.StartsWith(home.Path + "/", StringComparison.Ordinal) ? Path.Combine(folder, path[(home.Path.Length + 1)..].Replace('/', Path.DirectorySeparatorChar)) : null;
    }

    /// <summary>
    /// Folders beside an app's own that look like another account's (<c>~/.claude-work</c> with settings or sessions in it) and are neither added nor
    /// answered with Not now.
    /// </summary>
    public static List<(AppDefinition App, string Folder)> Found(IEnumerable<AppDefinition> defs, Settings s, IReadOnlyCollection<string> declined)
    {
        var found = new List<(AppDefinition, string)>();
        foreach (var d in defs.Where(d => d.Limits != null && d.Home != null))
        {
            var own = PathUtil.Expand(d.Home!.Path);
            try
            {
                found.AddRange(Directory.EnumerateDirectories(Path.GetDirectoryName(own)!, Path.GetFileName(own) + "-*")
                    .Where(f => Looks(d, f) && !declined.Any(n => Same(n, f)) && !s.LimitAccounts.Exists(a => a.App == d.Id && Same(a.Folder, f)))
                    .Order(StringComparer.OrdinalIgnoreCase).Select(f => (d, f)));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }

        return found;
    }

    /// <summary>The folder holds a settings file or logs where the app keeps them.</summary>
    public static bool Looks(AppDefinition d, string folder) => d.Home is { } home
        && (d.Configs.Any(c => c.Kind == "settings" && Moved(c.Path, home, folder) is { } f && File.Exists(f))
            || d.Logs.Any(l => l.Format != null && Moved(l.Path, home, folder) is { } f && Directory.Exists(f)));

    /// <summary>Adds the folder, named after it (".claude-work" is "work"); null when it is already shown (as the app's own sign-in or an account).</summary>
    public static LimitAccount? Add(Settings s, AppDefinition d, string folder, string ownFolder)
    {
        folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        if (Same(folder, ownFolder) || s.LimitAccounts.Any(a => a.App == d.Id && Same(a.Folder, folder)))
        {
            return null;
        }

        var leaf = Path.GetFileName(folder).TrimStart('.');
        var name = leaf.StartsWith(d.Id, StringComparison.OrdinalIgnoreCase) ? leaf[d.Id.Length..].Trim('-', '_', ' ', '.') : leaf;
        name = name.Length > 0 ? name : "2";
        var free = name;
        var n = 1;
        while (s.LimitAccounts.Any(a => a.App == d.Id && a.Name.Equals(free, StringComparison.OrdinalIgnoreCase)))
        {
            free = $"{name} {++n}";
        }

        var account = new LimitAccount(d.Id, free, folder);
        s.LimitAccounts.Add(account);
        return account;
    }

    /// <summary>Forgets the account (the folder is not touched).</summary>
    public static void Remove(Settings s, string id)
    {
        s.LimitAccounts.RemoveAll(a => Id(a) == id);
        s.LimitsEnabled.Remove(id);
        s.WidgetShow.Remove(id);
        s.AlertRules.RemoveAll(r => r.App == id);
    }

    /// <summary>Changes an account (its name, or whether its logs are read); its id stays.</summary>
    public static void Change(Settings s, string id, Func<LimitAccount, LimitAccount> change)
    {
        var at = s.LimitAccounts.FindIndex(a => Id(a) == id);
        if (at >= 0)
        {
            s.LimitAccounts[at] = change(s.LimitAccounts[at]);
        }
    }

    private static bool Same(string a, string b) => string.Equals(
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)),
        OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
}
