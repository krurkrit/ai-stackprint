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
    /// <summary>A setting's name as the Settings page words it; a key from another version is split into words ("logLineNumbers" → "Log line numbers").</summary>
    public static Phrase Setting(string key) => key switch
    {
        "hiddenApps" => Phrase.Of("setting.hiddenApps"),
        "hideNotInstalled" => Phrase.Of("setting.hideNotInstalled"),
        "projectApps" => Phrase.Of("setting.projectApps"),
        "language" => Phrase.Of("setting.language"),
        "theme" => Phrase.Of("setting.theme"),
        "fonts" => Phrase.Of("setting.fonts"),
        "logLineNumbers" => Phrase.Of("setting.logLineNumbers"),
        "fadeSeconds" => Phrase.Of("setting.fadeSeconds"),
        "animations" => Phrase.Of("setting.animations"),
        "virtualListRows" => Phrase.Of("setting.virtualListRows"),
        "light" => Phrase.Of("setting.light"),
        "dark" => Phrase.Of("setting.dark"),
        "chartColors" => Phrase.Of("setting.chartColors"),
        "limitsEnabled" => Phrase.Of("setting.limitsEnabled"),
        "limitAccounts" => Phrase.Of("setting.limitAccounts"),
        "showAccount" => Phrase.Of("setting.showAccount"),
        "checkStatus" => Phrase.Of("setting.checkStatus"),
        "loadWebImages" => Phrase.Of("setting.loadWebImages"),
        "limitsRefreshMinutes" => Phrase.Of("setting.limitsRefreshMinutes"),
        "usageArchiveEnabled" => Phrase.Of("setting.usageArchiveEnabled"),
        "usageArchiveDays" => Phrase.Of("setting.usageArchiveDays"),
        "trayEnabled" => Phrase.Of("setting.trayEnabled"),
        "startAtLogin" => Phrase.Of("setting.startAtLogin"),
        "widgetEnabled" => Phrase.Of("setting.widgetEnabled"),
        "widgetOnTop" => Phrase.Of("setting.widgetOnTop"),
        "widgetOpacity" => Phrase.Of("setting.widgetOpacity"),
        "widgetTheme" => Phrase.Of("setting.widgetTheme"),
        "widgetBackground" => Phrase.Of("setting.widgetBackground"),
        "widgetText" => Phrase.Of("setting.widgetText"),
        "widgetShow" => Phrase.Of("setting.widgetShow"),
        "alertsEnabled" => Phrase.Of("setting.alertsEnabled"),
        "alertHours" => Phrase.Of("setting.alertHours"),
        "alertRules" => Phrase.Of("setting.alertRules"),
        "checkUpdates" => Phrase.Of("setting.checkUpdates"),
        "checkLanguages" => Phrase.Of("setting.checkLanguages"),
        "showWhatsNew" => Phrase.Of("setting.showWhatsNew"),
        "autoUpdate" => Phrase.Of("setting.autoUpdate"),
        "checkItemUpdates" => Phrase.Of("setting.checkItemUpdates"),
        "updateHosts" => Phrase.Of("setting.updateHosts"),
        "benchmarksEnabled" => Phrase.Of("setting.benchmarksEnabled"),
        _ => Phrase.Raw(Words(key))
    };

    /// <summary>A model value: "price.input" → "Input price", "contextWindow" → "Context window".</summary>
    public static Phrase Model(string path) => path switch
    {
        "provider" => Phrase.Of("filter.provider"),
        "contextWindow" => Phrase.Of("transfer.model.context"),
        "maxOutput" => Phrase.Of("models.maxOutput"),
        "retires" => Phrase.Of("models.retires"),
        "price.input" => Phrase.Of("transfer.model.input"),
        "price.output" => Phrase.Of("transfer.model.output"),
        "price.cacheRead" => Phrase.Of("transfer.model.cacheRead"),
        "price.cacheWrite" => Phrase.Of("transfer.model.cacheWrite"),
        "price.cacheWrite1h" => Phrase.Of("transfer.model.cacheWrite1h"),
        _ => Phrase.Raw(Words(path.Replace('.', ' ')))
    };

    /// <summary>A changed model value as "model · Input price"; the part after " · " is the value's key.</summary>
    public static Phrase ModelChange(string what) =>
        what.LastIndexOf(" · ", StringComparison.Ordinal) is var at and >= 0 ? Phrase.Dots(Phrase.Raw(what[..at]), Model(what[(at + 3)..])) : Phrase.Raw(what);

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
