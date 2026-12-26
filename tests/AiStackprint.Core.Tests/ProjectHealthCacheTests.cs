// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class ProjectHealthCacheTests : IDisposable
{
    private readonly string _tmp = Directory.CreateTempSubdirectory("aiprojhealth-").FullName;
    private string CacheFile => Path.Combine(_tmp, "cache", "project-health.json");

    public void Dispose() => Directory.Delete(_tmp, true);

    private static HealthIssue Issue(string project, string text, bool warning) => new("Projects", Path.GetFileName(project), "claude-code", new Finding(Phrase.Raw(text), warning)) { Project = project };

    [Fact]
    public void The_last_findings_come_back_for_the_same_projects()
    {
        List<string> projects = ["/p/a", "/p/b"];
        ProjectHealthCache.Save(CacheFile, projects, [Issue("/p/a", "CLAUDE.md is over the limit.", true), Issue("/p/b", "Rule never loads.", false)]);

        var back = ProjectHealthCache.Load(CacheFile, projects);

        Assert.NotNull(back);
        Assert.Equal(2, back.Count);
        var a = back.Single(i => i.Project == "/p/a");
        Assert.Equal(("Projects", "a", "claude-code", "CLAUDE.md is over the limit.", true), (a.Area, a.Subject, a.App, a.Finding.Text.English, a.Finding.Warning));
    }

    [Fact]
    public void A_project_not_checked_last_time_means_none_so_the_count_is_not_too_low()
    {
        ProjectHealthCache.Save(CacheFile, ["/p/a"], [Issue("/p/a", "x", true)]);

        Assert.Null(ProjectHealthCache.Load(CacheFile, ["/p/a", "/p/new"]));
    }

    [Fact]
    public void A_removed_projects_findings_are_left_out()
    {
        ProjectHealthCache.Save(CacheFile, ["/p/a", "/p/gone"], [Issue("/p/a", "x", true), Issue("/p/gone", "y", true)]);

        var back = ProjectHealthCache.Load(CacheFile, ["/p/a"]);

        Assert.Equal("/p/a", Assert.Single(back!).Project);
    }

    [Fact]
    public void A_missing_or_broken_file_means_none()
    {
        Assert.Null(ProjectHealthCache.Load(CacheFile, []));
        Directory.CreateDirectory(Path.GetDirectoryName(CacheFile)!);
        File.WriteAllText(CacheFile, "{ not json");
        Assert.Null(ProjectHealthCache.Load(CacheFile, []));
    }
}
