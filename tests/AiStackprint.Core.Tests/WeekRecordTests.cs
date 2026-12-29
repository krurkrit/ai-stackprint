// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class WeekRecordTests : IDisposable
{
    private static readonly DateOnly _today = new(2026, 12, 28);
    private readonly string _tmp = Directory.CreateTempSubdirectory("aiweek-").FullName;

    private string Store => Path.Combine(_tmp, "cache", "recent-changes.json");

    public void Dispose() => Directory.Delete(_tmp, true);

    private static Change Change(string what, string name, string kind = "Skill", string? path = null, string? plugin = null) => new(what, kind, name, "demo", path ?? Path.Combine(Path.GetTempPath(), "u", name)) { Plugin = plugin };

    private void Note(int daysAgo, params Change[] changes) => WeekRecord.NoteChanges(Store, changes, [], _today.AddDays(-daysAgo));

    private List<string> Shown(int days = 6) => [.. WeekRecord.Load(Store).Changes(_today.AddDays(-days)).Select(c => $"{c.What} {c.Name}")];

    [Fact]
    public void The_newest_changes_come_first_and_old_ones_are_dropped()
    {
        Assert.Null(WeekRecord.Load(Store).Since);
        Note(20, Change("Added", "ancient"));
        Note(9, Change("Added", "older"));
        Note(2, Change("Added", "docx"));
        Note(0, Change("Removed", "pdf"));

        Assert.Equal(["Removed pdf", "Added docx"], Shown());
        Assert.Equal(["Removed pdf", "Added docx", "Added older"], Shown(30));
        Assert.Equal(_today.AddDays(-20), WeekRecord.Load(Store).Since);
    }

    [Fact]
    public void Added_and_removed_again_is_nothing_and_so_is_a_plugin_update()
    {
        Note(3, Change("Added", "try"));
        Note(1, Change("Removed", "try"), Change("Added", "kit", "Plugin", "/p/kit/1.1"), Change("Removed", "kit", "Plugin", "/p/kit/1.0"));
        Assert.Empty(Shown());

        Note(9, Change("Added", "old"));
        Note(0, Change("Removed", "old"));
        Assert.Equal(["Removed old"], Shown());   // it was there before the seven days
    }

    [Fact]
    public void Edits_config_files_and_parts_of_a_plugin_are_left_out()
    {
        Note(0, Change("Edited", "a"), Change("Added", "settings.json", "Config"), Change("Added", "draw", plugin: "kit@market"), Change("Added", "kit@market", "Plugin"));

        Assert.Equal(["Added kit@market"], Shown());
    }

    [Fact]
    public void A_project_added_to_the_list_installs_nothing()
    {
        var project = Path.Combine(_tmp, "shop");
        var deploy = Change("Added", "deploy", path: Path.Combine(project, ".claude", "skills", "deploy", "SKILL.md"));
        WeekRecord.NoteChanges(Store, [], [], _today);
        WeekRecord.NoteChanges(Store, [deploy], [project], _today);
        Assert.Empty(Shown());

        WeekRecord.NoteChanges(Store, [deploy with { Name = "test" }], [project], _today);
        Assert.Equal(["Added test"], Shown());

        WeekRecord.NoteChanges(Store, [deploy with { What = "Removed", Name = "lint" }], [], _today);
        Assert.Equal(["Added test"], Shown());
    }

    private static HealthIssue Issue(string subject, int days = 60, bool warning = true) => new("Models", subject, "demo", new(Phrase.Of("finding.hook.failed", ("days", days)), warning));

    private bool New(HealthIssue i) => WeekRecord.Load(Store).IsNew(i, _today.AddDays(-6));

    [Fact]
    public void Warnings_of_the_first_check_are_not_new_and_later_ones_are_for_a_week()
    {
        WeekRecord.NoteWarnings(Store, WeekRecord.Scan, [Issue("a")], _today.AddDays(-10));
        WeekRecord.NoteWarnings(Store, WeekRecord.Scan, [Issue("a"), Issue("b")], _today.AddDays(-8));
        WeekRecord.NoteWarnings(Store, WeekRecord.Scan, [Issue("a"), Issue("b"), Issue("c"), Issue("tip", warning: false)], _today);

        Assert.False(New(Issue("a")));
        Assert.False(New(Issue("b")));   // eight days ago
        Assert.True(New(Issue("c", days: 59)));   // the same warning, whatever its number
        Assert.False(New(Issue("tip")));
        Assert.Equal(_today.AddDays(-10), WeekRecord.Load(Store).CheckedSince(WeekRecord.Scan));
        Assert.Null(WeekRecord.Load(Store).CheckedSince(WeekRecord.Logs));
    }

    [Fact]
    public void Each_source_has_its_own_first_check_and_forgets_only_its_own()
    {
        WeekRecord.NoteWarnings(Store, WeekRecord.Logs, [Issue("hook")], _today.AddDays(-20));
        WeekRecord.NoteWarnings(Store, WeekRecord.Scan, [Issue("a")], _today);
        Assert.False(New(Issue("a")));

        WeekRecord.NoteWarnings(Store, WeekRecord.Logs, [Issue("hook")], _today);
        Assert.False(New(Issue("hook")));   // not read for weeks (the card was folded), and still the same one
    }

    [Fact]
    public void The_file_has_no_text_of_a_warning_and_a_broken_one_begins_again()
    {
        var hook = new HealthIssue("Hooks", "Stop", "demo", new(Phrase.Of("finding.hook.failed"))) { Hook = new Hook("Stop", null, "curl example.com", "command", "/u/settings.json") };
        WeekRecord.NoteWarnings(Store, WeekRecord.Logs, [hook], _today);
        Assert.DoesNotContain("curl", File.ReadAllText(Store));

        File.WriteAllText(Store, "{ not json");
        Assert.Null(WeekRecord.Load(Store).CheckedSince(WeekRecord.Logs));
        Note(0);
        Assert.Equal(_today, WeekRecord.Load(Store).Since);
    }
}
