// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// The AI apps used in a project: chosen when it is added (<see cref="SavedProject.Apps"/>), else the <c>projectApps</c> setting. The project page lists
/// only what these apps read; the scan, Health and the other pages still cover every app.
/// </summary>
public static class ProjectApps
{
    /// <summary>The app ids <paramref name="project"/> uses.</summary>
    public static IReadOnlySet<string> For(AppState s, string project) =>
        (s.ProjectApps.TryGetValue(project, out var mine) ? mine : s.Settings.ProjectApps).ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// Whether something of <paramref name="app"/> belongs on the page of a project that uses <paramref name="apps"/>: a chosen app, a shared folder
    /// (such as ~/.agents, read by several apps) or nothing tied to an app.
    /// </summary>
    public static bool Uses(IReadOnlySet<string> apps, string? app, AppState s) =>
        string.IsNullOrEmpty(app) || apps.Contains(app) || s.Def(app)?.Category == "shared";

    /// <summary>
    /// The apps to offer when choosing, by name: the installed ones and those already chosen (an app you uninstalled stays, to untick); never a
    /// shared folder (it always applies).
    /// </summary>
    public static List<AppInfo> Offered(IEnumerable<AppInfo> apps, IReadOnlySet<string> chosen) =>
        [.. apps.Where(a => (a.Installed || chosen.Contains(a.Id)) && a.Category != "shared").OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase)];
}
