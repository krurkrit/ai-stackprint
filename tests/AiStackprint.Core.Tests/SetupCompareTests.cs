// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class SetupCompareTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("setup-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private static AppDefinition App(string id) => new()
    {
        Id = id,
        Name = id,
        Skills = [new SkillSource { Level = "User", Path = "~/x" }],
        Configs = [new ConfigFile { Kind = "instructions", Level = "User", Path = "~/AGENTS.md" }, new ConfigFile { Kind = "mcp", Level = "User", Path = "~/mcp.json" }]
    };

    [Fact]
    public void A_skill_in_the_shared_folder_an_app_reads_is_that_apps_too()
    {
        var item = Skill("shared-agents", "deploy", "x");
        var reader = App("codex");
        reader.SharedSkills = Path.Combine(_dir, "shared-agents");

        var grid = SetupCompare.Build([item], [], [reader, App("other")], new HashSet<string> { "codex", "other" }, null);

        var row = Assert.Single(grid.Rows);
        Assert.Equal(SyncCell.Same, row.Cells["codex"].State);
        Assert.Equal(SyncCell.Missing, row.Cells["other"].State);
    }

    [Fact]
    public void New_skills_go_to_the_shared_folder_an_app_reads_and_every_file_is_listed()
    {
        var reader = App("codex");
        reader.Skills[0].Layout = "skill-folders";
        reader.SharedSkills = Path.Combine(_dir, "shared");
        var folder = Path.GetDirectoryName(Skill("a", "deploy", "x", ("run.py", "y")).Path)!;
        Directory.CreateDirectory(Path.Combine(folder, "docs"));
        File.WriteAllText(Path.Combine(folder, "docs", "notes.md"), "z");

        Assert.Equal(reader.SharedSkills, SkillManager.TargetRoot(reader, "User", null));
        Assert.Equal(["SKILL.md", "docs/notes.md", "run.py"], SkillManager.Files(folder).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void An_instruction_file_is_created_and_never_replaced()
    {
        var source = Path.Combine(_dir, "CLAUDE.md");
        File.WriteAllText(source, "rules");
        var target = Path.Combine(_dir, "other", "AGENTS.md");

        SetupSync.Create(source, target, new ChangeNote("Codex", "AGENTS.md", "test"), Path.Combine(_dir, "backups"));

        Assert.Equal("rules", File.ReadAllText(target));
        File.WriteAllText(source, "new rules");
        Assert.Throws<IOException>(() => SetupSync.Create(source, target, new ChangeNote("Codex", "AGENTS.md", "test"), Path.Combine(_dir, "backups")));
        Assert.Equal("rules", File.ReadAllText(target));
        Assert.EndsWith("AGENTS.md", SetupSync.InstructionsFile(App("x")));
    }

    private static Item At(Item skill, DateTime edited)
    {
        File.SetLastWriteTimeUtc(skill.Path, edited);
        Directory.SetLastWriteTimeUtc(Path.GetDirectoryName(skill.Path)!, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));   // folders made in the same instant, as on CI: their own time decides nothing
        return skill;
    }

    private Item Skill(string app, string name, string body, params (string File, string Text)[] more)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir, app, name)).FullName;
        var file = Path.Combine(folder, "SKILL.md");
        File.WriteAllText(file, body);
        foreach (var (f, t) in more)
        {
            File.WriteAllText(Path.Combine(folder, f), t);
        }

        return new Item("Skill", name, "", app, "User", file) { App = app };
    }

    private Item Instructions(string app, string text)
    {
        var file = Path.Combine(_dir, app + ".md");
        File.WriteAllText(file, text);
        return new Item("Config", app + ".md", "Instructions", app, "User", file) { App = app };
    }

    private static SetupGrid Grid(IEnumerable<Item> items, IEnumerable<McpServer>? servers = null) =>
        SetupCompare.Build([.. items], [.. servers ?? []], [App("a"), App("b"), App("c")], new HashSet<string> { "a", "b", "c" }, null);

    [Fact]
    public void A_skill_is_same_differs_or_missing_per_app()
    {
        var grid = Grid([Skill("a", "deploy", "x"), Skill("b", "deploy", "x"), Skill("a", "review", "old"), Skill("b", "review", "new"), Skill("c", "review", "new")]);

        var deploy = grid.Rows.Single(r => r.Name == "deploy");
        Assert.Equal([SyncCell.Same, SyncCell.Same, SyncCell.Missing], deploy.Cells.Values.Select(c => c.State));
        Assert.Equal(SyncStatus.Missing, deploy.Status);

        var review = grid.Rows.Single(r => r.Name == "review");
        Assert.Equal([SyncCell.Differs, SyncCell.Same, SyncCell.Same], review.Cells.Values.Select(c => c.State));   // the most common copy is the reference
        Assert.Equal(SyncStatus.Differs, review.Status);
    }

    [Fact]
    public void Two_against_two_has_no_same_and_every_copy_differs_with_its_version()
    {
        var grid = SetupCompare.Build([Skill("a", "x", "1"), Skill("b", "x", "1"), Skill("c", "x", "2")], [], [App("a"), App("b"), App("c"), App("d")],
            new HashSet<string> { "a", "b", "c", "d" }, null);
        var row = Assert.Single(grid.Rows);   // 2 against 1, d has none: a clear majority
        Assert.Equal([SyncCell.Same, SyncCell.Same, SyncCell.Differs, SyncCell.Missing], row.Cells.Values.Select(c => c.State));
        Assert.Equal([2, 1], row.Versions.Select(v => v.Apps.Count));

        var then = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);   // set by hand: files written in a row can share a time on Linux
        var tie = SetupCompare.Build([At(Skill("a", "y", "1"), then), At(Skill("b", "y", "1"), then), At(Skill("c", "y", "2"), then.AddDays(1)), At(Skill("d", "y", "2"), then.AddDays(1))], [], [App("a"), App("b"), App("c"), App("d")],
            new HashSet<string> { "a", "b", "c", "d" }, null);
        var split = Assert.Single(tie.Rows);
        Assert.All(split.Cells.Values, c => Assert.Equal(SyncCell.Differs, c.State));
        Assert.Equal([1, 1, 0, 0], split.Cells.Values.Select(c => c.Version));   // equally common: the newest is A
    }

    [Fact]
    public void A_skill_is_its_whole_folder()
    {
        var grid = Grid([Skill("a", "pdf", "same", ("run.py", "1")), Skill("b", "pdf", "same", ("run.py", "2"))]);

        Assert.Equal(SyncStatus.Differs, grid.Rows.Single().Status);
    }

    [Fact]
    public void Line_endings_and_trailing_spaces_do_not_count()
    {
        var grid = Grid([Instructions("a", "# Rules  \r\nUse tabs.\r\n\r\n"), Instructions("b", "# Rules\nUse tabs.")]);

        var row = Assert.Single(grid.Rows);
        Assert.Equal(("Global instructions", SyncStatus.Missing), (row.Name, row.Status));   // c has no file
        Assert.Equal([SyncCell.Same, SyncCell.Same, SyncCell.Missing], row.Cells.Values.Select(c => c.State));
    }

    [Fact]
    public void A_server_is_compared_by_its_definition_and_an_app_that_cannot_have_it_has_no_column()
    {
        var web = new McpServer("web", "npx web", "/a/mcp.json", null, false) { Apps = ["a"], Fingerprint = "1" };
        var web2 = web with { Apps = ["b"], Fingerprint = "2", File = "/b/mcp.json" };
        var defs = new[] { App("a"), App("b"), new AppDefinition { Id = "d", Name = "d" } };

        var grid = SetupCompare.Build([], [web, web2], defs, new HashSet<string> { "a", "b", "d" }, null);

        Assert.Equal(["a", "b"], grid.Apps[SetupCompare.Servers]);
        Assert.Equal(SyncStatus.Differs, grid.Rows.Single().Status);
        Assert.Equal("npx web", grid.Rows.Single().Cells["a"].Text);
    }

    [Fact]
    public void Apps_not_installed_and_plugin_or_bundled_skills_are_left_out()
    {
        var bundled = Skill("a", "built-in", "x") with { Bundled = true };
        var plugin = Skill("b", "from-plugin", "x") with { Plugin = "p" };

        var grid = SetupCompare.Build([bundled, plugin], [], [App("a"), App("b")], new HashSet<string> { "a" }, null);

        Assert.Empty(grid.Rows);
        Assert.Equal(["a"], grid.Apps[SetupCompare.Skills]);
    }

    [Fact]
    public void A_project_compares_only_that_projects_files()
    {
        var mine = Skill("a", "local", "x") with { Level = "Project", Project = "/p1" };
        var other = Skill("b", "elsewhere", "x") with { Level = "Project", Project = "/p2" };
        var defs = new[]
        {
            new AppDefinition { Id = "a", Name = "a", Skills = [new SkillSource { Level = "Project", Path = ".a" }] },
            new AppDefinition { Id = "b", Name = "b", Skills = [new SkillSource { Level = "Project", Path = ".b" }] }
        };

        var grid = SetupCompare.Build([mine, other], [], defs, new HashSet<string> { "a", "b" }, "/p1");

        Assert.Equal("local", grid.Rows.Single().Name);
    }

    [Fact]
    public void The_side_by_side_diff_pairs_changed_lines_and_shows_where_an_added_line_goes()
    {
        var rows = SetupDiff.Aligned("a\nold\nc\nd", "a\nnew\nc\nextra\nd");

        Assert.Equal([DiffKind.Same, DiffKind.Changed, DiffKind.Same, DiffKind.Added, DiffKind.Same], rows.Select(r => r.Kind));
        Assert.Equal([1, 2, 3, null, 4], rows.Select(r => r.Number));   // the added line has no number on the left: it goes after line 3
        Assert.Equal([1, 2, 3, 4, 5], rows.Select(r => r.RightNumber));   // each side counts its own lines
        Assert.Equal([-1, 0, -1, 1, -1], rows.Select(r => r.Block));
        Assert.Equal(("old", "new"), (rows[1].Left, rows[1].Right));
    }

    [Fact]
    public void Copying_a_change_across_takes_only_that_change_and_the_write_backs_up_first()
    {
        var rows = SetupDiff.Aligned("a\nold\nc", "a\nnew\nc\nextra");

        Assert.Equal("a\nnew\nc", SetupSync.Apply(rows, 0, toRight: false));   // the first change from the right into the left; the extra line stays out
        Assert.Equal("a\nold\nc\nextra", SetupSync.Apply(rows, 1, toRight: false));
        Assert.Equal("a\r\nb\r\n", SetupSync.Restyle("a\nb", "x\r\ny\r\n"));

        var file = Path.Combine(_dir, "w.md");
        File.WriteAllText(file, "old");
        var backup = SetupSync.Write([new SetupWrite(file, "new")], Path.Combine(_dir, "backups"), () => new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Local));
        Assert.Equal("new", File.ReadAllText(file));
        Assert.Equal("old", File.ReadAllText(Path.Combine(backup, "1", "w.md")));
        Assert.EndsWith("sync-20260102-030405", backup);
    }

    [Fact]
    public void Into_an_empty_file_every_line_is_one_added_block()
    {
        var rows = SetupDiff.Aligned("", "one\ntwo");

        Assert.All(rows, r => Assert.Equal(DiffKind.Added, r.Kind));
        Assert.Equal("one\ntwo", SetupSync.Apply(rows, 0, toRight: false));
        Assert.Equal("", SetupSync.Apply(rows, 0, toRight: true));
    }

    [Fact]
    public void A_chosen_reference_app_is_version_A_and_the_others_are_compared_with_it()
    {
        var items = new[] { Skill("a", "r", "1"), Skill("b", "r", "1"), Skill("c", "r", "2") };
        var defs = new[] { App("a"), App("b"), App("c") };
        var all = new HashSet<string> { "a", "b", "c" };

        var row = Assert.Single(SetupCompare.Build(items, [], defs, all, null, reference: "c").Rows);

        Assert.Equal("c", row.Reference);
        Assert.Equal([SyncCell.Differs, SyncCell.Differs, SyncCell.Same], row.Cells.Values.Select(x => x.State));   // a and b differ from c
        Assert.Equal(["c"], row.Versions[0].Apps);
        Assert.Null(Assert.Single(SetupCompare.Build(items, [], defs, all, null, reference: "zzz").Rows).Reference);   // no such app: the most common copy
    }

    [Fact]
    public void A_skills_files_say_which_changed_and_which_are_on_one_side()
    {
        string Make(string name, params (string File, string Text)[] files)
        {
            var d = Directory.CreateDirectory(Path.Combine(_dir, name)).FullName;
            foreach (var (f, t) in files)
            {
                File.WriteAllText(Path.Combine(d, f), t);
            }

            return d;
        }

        var files = SetupFiles.Compare(Make("l", ("SKILL.md", "1"), ("same.txt", "s"), ("gone.txt", "g")), Make("r", ("SKILL.md", "2"), ("same.txt", "s"), ("new.py", "n")));

        Assert.Equal([("SKILL.md", SetupFileState.Changed), ("gone.txt", SetupFileState.OnlyLeft), ("new.py", SetupFileState.OnlyRight), ("same.txt", SetupFileState.Same)],
            files.Select(f => (f.Name, f.State)));
    }

    [Fact]
    public void The_diff_marks_added_and_removed_lines_and_refuses_very_long_files()
    {
        Assert.Equal([DiffKind.Same, DiffKind.Changed, DiffKind.Same], SetupDiff.Aligned("# Rules\nUse tabs.\nEnd", "# Rules\nUse spaces.\nEnd").Select(r => r.Kind));
        Assert.Empty(SetupDiff.Aligned(string.Join('\n', Enumerable.Range(0, SetupDiff.Max + 1)), "x"));
    }
}
