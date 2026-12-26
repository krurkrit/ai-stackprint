// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Agents sync: replacing a whole skill backs it up first, and a change is put back once, refused when the copy changed since.</summary>
public sealed class ChangeBackupsTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("sync-backups-").FullName;
    private static readonly DateTime _first = new(2026, 12, 19, 9, 12, 0, DateTimeKind.Local), _later = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Local);

    public void Dispose()
    {
        ChangeBackups.Delete(_dir);   // read-only files too
    }

    private string Backups => Path.Combine(_dir, "backups");

    /// <summary>The app whose User skills folder is <c>_dir/app</c>.</summary>
    private AppDefinition Def(string app) => new() { Id = app, Name = "Codex CLI", Skills = [new SkillSource { Level = "User", Path = Path.Combine(_dir, app) }] };

    private string Skill(string app, params (string Name, string Text)[] files)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir, app, "code-review")).FullName;
        foreach (var (name, text) in files)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, name))!);
            File.WriteAllText(Path.Combine(folder, name), text);
        }

        return folder;
    }

    [Fact]
    public void Replacing_a_skill_makes_it_a_copy_and_keeps_the_old_folder_in_the_backup()
    {
        var target = Skill("codex", ("SKILL.md", "old"), ("old-checklist.md", "x"), ("run.py", "same"));
        var source = Skill("claude", ("SKILL.md", "new"), ("notes.md", "y"), ("run.py", "same"));
        var seen = ChangeBackups.Stamp(target);

        Assert.Equal("1 changed, 1 added, 1 removed", SetupSync.Summary(SetupSync.ReplaceFiles(target, source)).English);
        var folder = SetupSync.Replace(source, target, Def("codex"), seen, Backups, "code-review", () => _first);

        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "SKILL.md")));
        Assert.True(File.Exists(Path.Combine(target, "notes.md")));
        Assert.False(File.Exists(Path.Combine(target, "old-checklist.md")));
        Assert.Equal("x", File.ReadAllText(Path.Combine(folder, "1", "code-review", "old-checklist.md")));
        Assert.False(Directory.Exists(Path.Combine(_dir, "codex", ".code-review.new")));   // the copy made beside it was swapped in
        var backup = Assert.Single(ChangeBackups.List(Backups));
        Assert.Equal(("Codex CLI", "code-review", "Skill · 1 changed, 1 added, 1 removed"), (backup.Apps, backup.Item, backup.What));
        Assert.Null(ChangeBackups.Why(backup));
    }

    [Fact]
    public void A_restore_puts_the_old_copy_back_and_can_itself_be_undone()
    {
        var target = Skill("codex", ("SKILL.md", "old"), ("old-checklist.md", "x"));
        var source = Skill("claude", ("SKILL.md", "new"), ("notes.md", "y"));
        SetupSync.Replace(source, target, Def("codex"), null, Backups, "code-review", () => _first);

        var undo = ChangeBackups.Restore(ChangeBackups.List(Backups)[0], Backups, () => _later);

        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "SKILL.md")));
        Assert.True(File.Exists(Path.Combine(target, "old-checklist.md")));
        Assert.False(File.Exists(Path.Combine(target, "notes.md")));
        var list = ChangeBackups.List(Backups);
        Assert.Equal(2, list.Count);
        Assert.Equal(undo, list[0].Folder);   // newest first: the copy taken before the restore
        Assert.Equal((ChangeKind.Restore, $"Put back the copy from {_first.ToString("d MMM HH:mm", System.Globalization.CultureInfo.CurrentCulture)}"), (list[0].Kind, list[0].What));
        Assert.Null(ChangeBackups.Why(list[0]));
        Assert.StartsWith("Restored ", ChangeBackups.Why(list[1])!.English);   // once only

        ChangeBackups.Restore(list[0], Backups, () => _later.AddMinutes(1));
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "SKILL.md")));
    }

    [Fact]
    public void A_copy_that_changed_since_is_neither_replaced_nor_restored_over()
    {
        var target = Skill("codex", ("SKILL.md", "old"));
        var source = Skill("claude", ("SKILL.md", "new"));
        var seen = ChangeBackups.Stamp(target);
        File.WriteAllText(Path.Combine(target, "SKILL.md"), "edited by hand");

        Assert.Throws<SyncConflictException>(() => SetupSync.Replace(source, target, Def("codex"), seen, Backups, "code-review"));
        Assert.Equal("edited by hand", File.ReadAllText(Path.Combine(target, "SKILL.md")));
        Assert.Empty(ChangeBackups.List(Backups));

        SetupSync.Replace(source, target, Def("codex"), null, Backups, "code-review", () => _first);
        File.WriteAllText(Path.Combine(target, "SKILL.md"), "edited again");
        var backup = Assert.Single(ChangeBackups.List(Backups));
        Assert.StartsWith("Changed since: edited", ChangeBackups.Why(backup)!.English);
        Assert.Throws<SaidException>(() => ChangeBackups.Restore(backup, Backups));
        Assert.Equal("edited again", File.ReadAllText(Path.Combine(target, "SKILL.md")));
    }

    [Fact]
    public void A_folder_with_read_only_files_is_replaced_and_its_hidden_files_kept_in_the_backup()
    {
        var target = Skill("codex", ("SKILL.md", "old"), (".git/objects/ab", "blob"));
        File.SetAttributes(Path.Combine(target, ".git", "objects", "ab"), FileAttributes.ReadOnly);
        var source = Skill("claude", ("SKILL.md", "new"));

        var folder = SetupSync.Replace(source, target, Def("codex"), null, Backups, "code-review", () => _first);

        Assert.False(Directory.Exists(Path.Combine(target, ".git")));
        Assert.True(File.Exists(Path.Combine(folder, "1", "code-review", ".git", "objects", "ab")));
    }

    [Fact]
    public void Replace_refuses_anything_but_one_skill_folder_in_the_apps_skills_folder()
    {
        var source = Skill("claude", ("SKILL.md", "new"));
        var target = Skill("codex", ("SKILL.md", "old"));
        var other = Directory.CreateDirectory(Path.Combine(_dir, "codex", "deploy")).FullName;
        File.WriteAllText(Path.Combine(other, "SKILL.md"), "keep");
        var root = Path.Combine(_dir, "codex");
        var empty = Directory.CreateDirectory(Path.Combine(root, "empty")).FullName;

        Assert.Null(SetupSync.CannotReplace(target, Def("codex")));
        Assert.Equal("Its folder is not there any more.", SetupSync.CannotReplace(Path.Combine(root, "nowhere"), Def("codex"))!.English);
        Assert.Equal("Its folder has no SKILL.md, so it is left alone.", SetupSync.CannotReplace(root, Def("codex"))!.English);   // a flat skill's "folder" is the whole skills folder
        Assert.Equal("Its folder has no SKILL.md, so it is left alone.", SetupSync.CannotReplace(empty, Def("codex"))!.English);
        Assert.Equal("It is not in one of Codex CLI's skills folders, so it is left alone.", SetupSync.CannotReplace(target, Def("claude"))!.English);
        Assert.Throws<SaidException>(() => SetupSync.Replace(source, root, Def("codex"), null, Backups, ""));
        Assert.Throws<SaidException>(() => SetupSync.Replace(empty, target, Def("codex"), null, Backups, ""));

        Assert.Equal("keep", File.ReadAllText(Path.Combine(other, "SKILL.md")));
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "SKILL.md")));
        Assert.False(Directory.Exists(Backups));
    }

    [Fact]
    public void A_skill_in_the_shared_agents_folder_can_be_replaced()
    {
        var target = Skill("shared", ("SKILL.md", "old"));
        var app = Def("codex");
        app.SharedSkills = Path.Combine(_dir, "shared");

        Assert.Null(SetupSync.CannotReplace(target, app));
    }

    [Fact]
    public void Saved_changes_to_a_file_are_listed_and_restored()
    {
        var file = Path.Combine(_dir, "GEMINI.md");
        File.WriteAllText(file, "old");

        var folder = SetupSync.Write([new SetupWrite(file, "new", "old")], Backups, () => _first, "Gemini CLI", "Global instructions", "Instruction file · saved");
        var again = SetupSync.Write([new SetupWrite(file, "newer", "new")], Backups, () => _first, "Gemini CLI", "Global instructions", "Instruction file · saved");

        Assert.NotEqual(folder, again);   // the same second: a folder of its own
        var older = ChangeBackups.List(Backups).Single(b => b.Folder == folder);
        Assert.StartsWith("Changed since", ChangeBackups.Why(older)!.English);
        ChangeBackups.Restore(ChangeBackups.List(Backups).Single(b => b.Folder == again), Backups, () => _later);
        Assert.Equal("new", File.ReadAllText(file));
    }

    [Fact]
    public void A_broken_manifest_is_left_out()
    {
        var folder = ChangeBackups.NewFolder(Backups, ChangeKind.Sync, _first);
        File.WriteAllText(Path.Combine(folder, ChangeBackups.Manifest), "{ not json");

        Assert.Empty(ChangeBackups.List(Backups));
        Assert.Empty(ChangeBackups.List(Path.Combine(_dir, "none")));
    }
}
