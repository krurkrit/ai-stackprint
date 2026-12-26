// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The last scan saved for the next start, the changes of later scans, and the watcher that starts them.</summary>
public sealed class ScanSnapshotTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("aiscan-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private string File => Path.Combine(_dir, "scan-result.json");

    private string Data(string name, string text)
    {
        var f = Path.Combine(_dir, name);
        System.IO.File.WriteAllText(f, text);
        return f;
    }

    private static ScanSnapshot Scan(string skill = "review")
    {
        var item = new Item("Skill", skill, "Reviews code", "Demo", "User", "/skills/" + skill + "/SKILL.md") { App = "demo", Keywords = ["code"] };
        return new([item], [new AppInfo("demo", "Demo", "agent", null, true, "/demo")], [new HealthIssue("Skills", skill, "demo", new Finding(Phrase.Raw("No description")), item)],
            [new McpServer("files", "npx files", "/demo/mcp.json", null, false)], [new Hook("Stop", null, "say done", "command", "/demo/settings.json")], [new Permission("Allow", "Bash(git *)", "/demo/settings.json")]);
    }

    [Fact]
    public void A_saved_scan_is_read_back_under_the_same_key_with_each_issue_pointing_at_its_item()
    {
        var key = ScanSnapshot.Key([Data("settings.json", "{}")]);
        Assert.True(ScanSnapshot.Save(key, Scan(), File));

        var back = ScanSnapshot.Load(key, File);
        Assert.NotNull(back);
        Assert.Equal("review", Assert.Single(back.Items).Name);
        Assert.Equal(["code"], back.Items[0].Keywords);
        Assert.Same(back.Items[0], Assert.Single(back.Issues).Item);   // kept once, as a place in the items
        Assert.Equal("files", Assert.Single(back.Mcp).Name);
        Assert.Equal("say done", Assert.Single(back.Hooks).What);
        Assert.Equal("Bash(git *)", Assert.Single(back.Permissions).Rule);
        Assert.Equal("demo", Assert.Single(back.Apps).Id);
    }

    [Fact]
    public void A_changed_data_file_or_a_damaged_file_gives_nothing()
    {
        string[] files = [Data("settings.json", "{}"), Data("apps.json", "[]"), Path.Combine(_dir, "projects.json")];   // the last one is not there: the defaults
        var key = ScanSnapshot.Key(files);
        ScanSnapshot.Save(key, Scan(), File);
        Assert.Equal(key, ScanSnapshot.Key(files));
        Assert.NotNull(ScanSnapshot.Load(key, File));

        Data("projects.json", """["/p"]""");
        Assert.NotEqual(key, ScanSnapshot.Key(files));   // a project added
        Data("projects.json", "");
        Assert.NotEqual(key, ScanSnapshot.Key(files));   // an empty file is not a missing one
        System.IO.File.Delete(files[2]);
        Data("settings.json", """{"theme":"Dark"}""");
        Assert.Null(ScanSnapshot.Load(ScanSnapshot.Key(files), File));

        System.IO.File.WriteAllText(File, "{ cut sh");
        Assert.Null(ScanSnapshot.Load(key, File));
        Assert.Null(ScanSnapshot.Load(key, Path.Combine(_dir, "none.json")));
    }

    [Fact]
    public void Saving_the_same_scan_again_says_so_and_does_not_write()
    {
        var key = ScanSnapshot.Key([]);
        Assert.True(ScanSnapshot.Save(key, Scan(), File));
        var written = System.IO.File.GetLastWriteTimeUtc(File);
        System.IO.File.SetLastWriteTimeUtc(File, written.AddMinutes(-5));

        Assert.False(ScanSnapshot.Save(key, Scan(), File));
        Assert.Equal(written.AddMinutes(-5), System.IO.File.GetLastWriteTimeUtc(File));
        Assert.True(ScanSnapshot.Save(key, Scan("tests"), File));   // another skill
    }

    [Fact]
    public void Later_changes_join_the_ones_shown_since_the_earlier_time()
    {
        static Change C(string what, string name) => new(what, "Skill", name, "demo", "/s/" + name);
        var since = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Local);
        var shown = new ScanChanges([C("Added", "a"), C("Added", "b"), C("Removed", "c"), C("Edited", "d")], since);
        var later = new ScanChanges([C("Removed", "a"), C("Edited", "b"), C("Added", "c"), C("Removed", "d"), C("Added", "e")], since.AddHours(1));

        var all = ScanDiff.Then(shown, later);
        Assert.Equal(since, all.Since);
        Assert.Equal(["b:Added", "c:Edited", "d:Removed", "e:Added"], all.Changes.Select(c => c.Name + ":" + c.What).Order());
    }

    [Fact]
    public void The_watcher_names_existing_folders_whole_and_files_or_missing_ones_by_name_in_the_nearest_folder()
    {
        var home = Path.Combine(_dir, "home");
        var skills = Directory.CreateDirectory(Path.Combine(home, ".demo", "skills")).FullName;
        System.IO.File.WriteAllText(Path.Combine(home, ".demo", "settings.json"), "{}");
        var project = Directory.CreateDirectory(Path.Combine(_dir, "proj")).FullName;
        var def = new AppDefinition
        {
            Id = "demo",
            Detect = [Path.Combine(home, ".demo")],
            Skills = [new SkillSource { Path = skills }, new SkillSource { Path = ".demo/skills", Level = "Project" }],
            Configs = [new ConfigFile { Path = Path.Combine(home, ".demo", "settings.json") }, new ConfigFile { Path = Path.Combine(home, ".later", "a", "b.json") }]
        };

        var t = ScanWatcher.For([def], [project]);
        Assert.Contains(new ScanWatcher.Target(home, ".demo", false), t);   // installed or removed
        Assert.Contains(new ScanWatcher.Target(skills, null, true), t);
        Assert.Contains(new ScanWatcher.Target(Path.Combine(home, ".demo"), "settings.json", false), t);
        Assert.Contains(new ScanWatcher.Target(home, ".later", false), t);   // not there yet: its first missing name
        Assert.Contains(new ScanWatcher.Target(project, ".demo", false), t);
        Assert.DoesNotContain(t, x => x.Folder.Length < project.Length && x.Name == "proj");   // never above the project
    }

    [Fact]
    public async Task A_project_watcher_does_not_count_builds_or_dependencies()
    {
        var project = Directory.CreateDirectory(Path.Combine(_dir, "proj")).FullName;
        var modules = Directory.CreateDirectory(Path.Combine(project, "node_modules", "left-pad")).FullName;
        var bin = Directory.CreateDirectory(Path.Combine(project, "src", "bin")).FullName;
        var calls = 0;
        using var w = new ScanWatcher([new ScanWatcher.Target(project, null, true)], () => Interlocked.Increment(ref calls), TimeSpan.FromMilliseconds(200), skipBuilds: true);
        var ct = TestContext.Current.CancellationToken;

        await System.IO.File.WriteAllTextAsync(Path.Combine(modules, "index.js"), "x", ct);
        await System.IO.File.WriteAllTextAsync(Path.Combine(bin, "app.dll"), "x", ct);
        await Task.Delay(700, ct);
        Assert.Equal(0, calls);

        await System.IO.File.WriteAllTextAsync(Path.Combine(project, "src", "app.ts"), "x", ct);
        for (var i = 0; i < 50 && Volatile.Read(ref calls) == 0; i++)
        {
            await Task.Delay(100, ct);
        }

        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task The_watcher_calls_once_after_changes_to_what_it_watches_and_not_for_other_files()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir, "cfg")).FullName;
        var calls = 0;
        using var w = new ScanWatcher([new ScanWatcher.Target(folder, "settings.json", false)], () => Interlocked.Increment(ref calls), TimeSpan.FromMilliseconds(200));
        Assert.Equal(1, w.Count);

        await System.IO.File.WriteAllTextAsync(Path.Combine(folder, "history.jsonl"), "x", TestContext.Current.CancellationToken);
        await Task.Delay(600, TestContext.Current.CancellationToken);
        Assert.Equal(0, calls);   // not a watched name

        await System.IO.File.WriteAllTextAsync(Path.Combine(folder, "settings.json"), "{}", TestContext.Current.CancellationToken);
        await System.IO.File.WriteAllTextAsync(Path.Combine(folder, "settings.json"), "{ }", TestContext.Current.CancellationToken);
        for (var i = 0; i < 50 && Volatile.Read(ref calls) == 0; i++)
        {
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        await Task.Delay(400, TestContext.Current.CancellationToken);
        Assert.Equal(1, calls);   // one call after the burst
    }
}
