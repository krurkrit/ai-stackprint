// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// The projects' Health findings of the last run (cache/project-health.json), shown at start while the projects are checked again, so the Health
/// count does not wait for them. The findings' text and the project folders; a missing or unreadable file only means the start waits as before.
/// </summary>
public static class ProjectHealthCache
{
    public static string File => Path.Combine(DataFolder.Cache, "project-health.json");

    private sealed record Saved(List<string> Projects, List<Issue> Issues);

    private sealed record Issue(string Project, string Subject, string App, Phrase Text, bool Warning);

    /// <summary>
    /// The saved findings of <paramref name="projects"/>, or null when one of them was not checked last time (the count would be too low).
    /// Findings of projects no longer in the list are left out.
    /// </summary>
    public static List<HealthIssue>? Load(string file, IReadOnlyCollection<string> projects)
    {
        Saved? saved;
        try { saved = JsonSerializer.Deserialize<Saved>(System.IO.File.ReadAllText(file)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }

        if (saved?.Projects == null || saved.Issues == null || !projects.All(p => saved.Projects.Contains(p, StringComparer.Ordinal)))
        {
            return null;
        }

        var wanted = projects.ToHashSet(StringComparer.Ordinal);
        return [.. saved.Issues.Where(i => i.Project != null && wanted.Contains(i.Project)).Select(i => new HealthIssue("Projects", i.Subject ?? "", i.App ?? "", new(i.Text ?? Phrase.Raw(""), i.Warning)) { Project = i.Project })];
    }

    public static List<HealthIssue>? Load(IReadOnlyCollection<string> projects) => Load(File, projects);

    /// <summary>Writes the findings of the checked <paramref name="projects"/>; a failed write only means the next start waits for the checks.</summary>
    public static void Save(string file, IEnumerable<string> projects, IEnumerable<HealthIssue> issues)
    {
        var saved = new Saved([.. projects], [.. issues.Where(i => i.Project != null).Select(i => new Issue(i.Project!, i.Subject, i.App, i.Finding.Text, i.Finding.Warning))]);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            var tmp = file + ".tmp";
            System.IO.File.WriteAllText(tmp, JsonSerializer.Serialize(saved));
            System.IO.File.Move(tmp, file, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    public static void Save(IEnumerable<string> projects, IEnumerable<HealthIssue> issues) => Save(File, projects, issues);
}
