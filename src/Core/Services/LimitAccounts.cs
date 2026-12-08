// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>More accounts of one app. Each is shown as an app of its own with id "claude@work", so limits, history, alerts and the widget need nothing more.</summary>
public static class LimitAccounts
{
    public static string Id(LimitAccount a) => a.App + "@" + a.Name;

    public static IEnumerable<AppDefinition> Definitions(IReadOnlyList<AppDefinition> defs, Settings s)
    {
        foreach (var a in s.LimitAccounts)
        {
            if (defs.FirstOrDefault(d => d.Id == a.App) is { Limits: not null } d)
            {
                yield return new AppDefinition
                {
                    Id = Id(a),
                    Name = $"{d.Name} · {a.Name}",
                    Category = d.Category,
                    Logo = d.Logo,
                    Limits = d.Limits,
                    AccountOf = d.Id,
                    AccountFolder = a.Folder
                };
            }
        }
    }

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
    }

    private static bool Same(string a, string b) => string.Equals(
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)),
        OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
}
