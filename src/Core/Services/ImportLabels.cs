// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;

namespace AiStackprint.Services;

/// <summary>
/// The words the import preview shows for a settings key ("checkUpdates" → "Check for updates") or a model value ("price.input" → "Input price"),
/// so the user reads what they know from the app, not the file's key names.
/// </summary>
public static class ImportLabels
{
    private static readonly Dictionary<string, string> _settings = new(StringComparer.Ordinal)
    {
        ["hiddenApps"] = "Hidden apps",
        ["light"] = "Light theme colors",
        ["dark"] = "Dark theme colors",
        ["chartColors"] = "Generated chart colors",
        ["fadeSeconds"] = "New log lines (seconds)",
        ["virtualListRows"] = "Rows built in long lists",
        ["limitsEnabled"] = "Live limits",
        ["limitsRefreshMinutes"] = "Live limits refresh (minutes)",
        ["usageArchiveEnabled"] = "Keep usage counts",
        ["usageArchiveDays"] = "Keep usage counts for (days)",
        ["trayEnabled"] = "Keep running in the tray",
        ["widgetEnabled"] = "Usage widget",
        ["widgetOnTop"] = "Widget on top",
        ["widgetShow"] = "Limits the widget shows",
        ["alertsEnabled"] = "Send alerts",
        ["alertHours"] = "Alerts active hours",
        ["alertRules"] = "Alert rules",
        ["checkUpdates"] = "Check for updates",
        ["autoUpdate"] = "Update automatically",
        ["checkItemUpdates"] = "Check apps, plugins and skills for updates",
        ["updateHosts"] = "Hosts allowed for update checks",
        ["benchmarksEnabled"] = "Benchmarks",
    };

    /// <summary>A setting's name as the Settings page words it; a key not listed is split into words ("logLineNumbers" → "Log line numbers").</summary>
    public static string Setting(string key) => _settings.TryGetValue(key, out var label) ? label : Words(key);

    /// <summary>A model value: "price.input" → "Input price", "contextWindow" → "Context window".</summary>
    public static string Model(string path) =>
        path.StartsWith("price.", StringComparison.Ordinal) ? Words(path["price.".Length..]) + " price" : Words(path.Replace('.', ' '));

    /// <summary>A changed model value as "model · Input price"; the part after " · " is the value's key.</summary>
    public static string ModelChange(string what) =>
        what.LastIndexOf(" · ", StringComparison.Ordinal) is var at and >= 0 ? what[..(at + 3)] + Model(what[(at + 3)..]) : what;

    /// <summary>"cacheRead" → "Cache read": camel case into words, the first capitalized.</summary>
    private static string Words(string key)
    {
        var sb = new StringBuilder(key.Length + 4);
        foreach (var c in key.Trim())
        {
            if (sb.Length == 0)
            {
                sb.Append(char.ToUpperInvariant(c));
            }
            else if (char.IsUpper(c))
            {
                sb.Append(' ').Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }
}
