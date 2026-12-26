// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>History: each change AI Stackprint makes leaves a record beside its backup, and a restore puts it back (and can itself be undone), or says why not.</summary>
public sealed class ChangeHistoryTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("change-history-").FullName;
    private static readonly ChangeNote _note = new("Claude Code", "settings.json", "cleanupPeriodDays set to 90");

    public void Dispose() => ChangeBackups.Delete(_dir);

    private string Backups => Path.Combine(_dir, "backups");

    private string Write(string rel, string text)
    {
        var path = Path.Combine(_dir, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        return path;
    }

    [Fact]
    public void A_saved_config_is_recorded_and_restored_and_the_restore_can_be_undone()
    {
        var file = Write("settings.json", "{ \"a\": 1 }");
        ConfigEditor.Save(file, "{ \"a\": 2 }", ConfigEditor.StampOf(file), _note, Backups);

        var r = Assert.Single(ChangeBackups.List(Backups));
        Assert.Equal((ChangeKind.Config, "Claude Code", "settings.json", "cleanupPeriodDays set to 90"), (r.Kind, r.Apps, r.Item, r.What));
        Assert.Equal(file, Assert.Single(r.Entries).Path);
        Assert.StartsWith("config-", Path.GetFileName(r.Folder));
        Assert.Null(ChangeBackups.Why(r));

        ChangeBackups.Restore(r, Backups);
        Assert.Equal("{ \"a\": 1 }", File.ReadAllText(file));
        var list = ChangeBackups.List(Backups);
        var undo = list.Single(c => c.Kind == ChangeKind.Restore);
        Assert.Equal(("Claude Code", "settings.json"), (undo.Apps, undo.Item));
        Assert.StartsWith("Put back the copy from ", undo.What);
        Assert.StartsWith("Restored ", ChangeBackups.Why(list.Single(c => c.Kind == ChangeKind.Config))!.English);

        ChangeBackups.Restore(undo, Backups);
        Assert.Equal("{ \"a\": 2 }", File.ReadAllText(file));
    }

    [Fact]
    public void A_created_file_is_removed_by_its_restore_and_kept_in_the_backups_and_refused_once_edited()
    {
        var file = Path.Combine(_dir, "proj", "AGENTS.md");
        ConfigEditor.Create(file, "rules", _note, Backups);
        var r = Assert.Single(ChangeBackups.List(Backups));
        Assert.Null(Assert.Single(r.Entries).Copy);

        File.WriteAllText(file, "rules, edited by hand");
        Assert.StartsWith("Changed since: edited", ChangeBackups.Why(r)!.English);
        Assert.Throws<SaidException>(() => ChangeBackups.Restore(r, Backups));
        Assert.True(File.Exists(file));

        File.WriteAllText(file, "rules");
        var undo = ChangeBackups.Restore(r, Backups);
        Assert.False(File.Exists(file));
        Assert.Equal("rules", File.ReadAllText(Path.Combine(undo, "1", "AGENTS.md")));   // removed into the backups, never deleted
    }

    [Fact]
    public void A_removed_skill_goes_back_only_while_its_place_is_empty()
    {
        var folder = Path.Combine(_dir, "skills", "old-notes");
        Write(Path.Combine("skills", "old-notes", "SKILL.md"), "notes");
        var skill = new Item("Skill", "old-notes", "", "Gemini CLI", "User", Path.Combine(folder, "SKILL.md"));
        SkillManager.Remove(skill, new ChangeNote("Gemini CLI", "old-notes", "Moved to the backups folder"), Backups);
        Assert.False(Directory.Exists(folder));

        var r = Assert.Single(ChangeBackups.List(Backups));
        Assert.Equal(ChangeKind.SkillRemove, r.Kind);
        Write(Path.Combine("skills", "old-notes", "SKILL.md"), "another");
        Assert.Equal("A skill named old-notes is there now", ChangeBackups.Why(r)!.English);

        ChangeBackups.Delete(folder);
        ChangeBackups.Restore(r, Backups);
        Assert.Equal("notes", File.ReadAllText(Path.Combine(folder, "SKILL.md")));
    }

    [Fact]
    public void A_copied_skill_is_recorded_and_its_restore_takes_it_out_again()
    {
        var source = Path.Combine(_dir, "src", "pdf");
        Write(Path.Combine("src", "pdf", "SKILL.md"), "pdf");
        var dest = SkillManager.Install(source, Path.Combine(_dir, "codex"), new ChangeNote("Codex", "pdf", "Copied from " + source), ChangeKind.Sync, Backups);

        var r = Assert.Single(ChangeBackups.List(Backups));
        Assert.Equal((ChangeKind.Sync, "Codex", "pdf"), (r.Kind, r.Apps, r.Item));
        ChangeBackups.Restore(r, Backups);
        Assert.False(Directory.Exists(dest));
        Assert.True(Directory.Exists(source));
    }

    [Fact]
    public void A_skill_update_keeps_the_old_folder_and_the_command()
    {
        var folder = Path.Combine(_dir, "skills", "deploy");
        Write(Path.Combine("skills", "deploy", "SKILL.md"), "v1");
        var when = new DateTime(2026, 12, 19, 11, 5, 0, DateTimeKind.Local);
        var change = UpdateManager.Backup(folder, Backups, when);
        File.WriteAllText(Path.Combine(folder, "SKILL.md"), "v2");   // what git pull did
        var command = UpdateManager.GitCommand(folder);
        Assert.True(UpdateManager.Record(change, folder, new ChangeNote("Claude Code", "deploy", "git pull --ff-only: a1b2c3d → e4f5a6b"), command, when));

        var r = Assert.Single(ChangeBackups.List(Backups));
        Assert.Equal((ChangeKind.SkillUpdate, when), (r.Kind, r.When));
        Assert.Equal(command, r.Command);
        ChangeBackups.Restore(r, Backups);
        Assert.Equal("v1", File.ReadAllText(Path.Combine(folder, "SKILL.md")));
    }

    [Theory]
    [InlineData(ChangeKind.Trash, "In the ")]
    [InlineData(ChangeKind.PluginRemove, "No backup: ")]
    [InlineData(ChangeKind.AppUpdate, "No backup: ")]
    public void A_change_with_no_backup_says_why_and_its_restore_touches_nothing(string kind, string why)
    {
        Assert.True(ChangeBackups.Note(Backups, kind, new ChangeNote("Claude Code", "git-helper@mk", "claude plugin uninstall git-helper@mk"), DateTime.Now, command: ["claude", "plugin", "uninstall", "git-helper@mk"]));
        var r = Assert.Single(ChangeBackups.List(Backups));
        var before = Directory.GetDirectories(Backups).Length;

        Assert.StartsWith(why, ChangeBackups.Why(r)!.English);
        Assert.Throws<SaidException>(() => ChangeBackups.Restore(r, Backups));
        Assert.Equal(before, Directory.GetDirectories(Backups).Length);
        Assert.Null(ChangeBackups.List(Backups)[0].Restored);
    }

    [Fact]
    public void A_missing_backup_copy_is_named()
    {
        var file = Write("settings.json", "{}");
        ConfigEditor.Save(file, "{ \"b\": 1 }", ConfigEditor.StampOf(file), _note, Backups);
        var r = Assert.Single(ChangeBackups.List(Backups));
        ChangeBackups.Delete(Path.Combine(r.Folder, "1"));

        Assert.Equal("Its backup is missing", ChangeBackups.Why(r)!.English);
    }

    [Fact]
    public void An_agents_sync_record_written_before_history_is_read_and_restored_in_place()
    {
        var file = Write("GEMINI.md", "new");
        var folder = Directory.CreateDirectory(Path.Combine(Backups, "sync-20261219-091200")).FullName;
        Directory.CreateDirectory(Path.Combine(folder, "1"));
        File.WriteAllText(Path.Combine(folder, "1", "GEMINI.md"), "old");
        File.WriteAllText(Path.Combine(folder, ChangeBackups.OldManifest), $$"""
            { "When": "2026-12-19T09:12:00", "Apps": "Gemini CLI", "Item": "Global instructions", "What": "Instruction file · saved",
              "Entries": [ { "Path": {{System.Text.Json.JsonSerializer.Serialize(file)}}, "Copy": "1/GEMINI.md", "After": "{{ChangeBackups.Stamp(file)}}", "IsFolder": false } ] }
            """);

        var r = Assert.Single(ChangeBackups.List(Backups));
        Assert.Equal(ChangeKind.Sync, r.Kind);
        Assert.Empty(ChangeBackups.Older(Backups));
        ChangeBackups.Restore(r, Backups);

        Assert.Equal("old", File.ReadAllText(file));
        Assert.False(File.Exists(Path.Combine(folder, ChangeBackups.Manifest)));
        Assert.NotNull(ChangeBackups.List(Backups).Single(c => c.Folder == folder).Restored);
    }

    [Fact]
    public void Older_backups_are_the_folders_without_a_record_and_files_in_the_backups_folder_are_not_listed()
    {
        Write(Path.Combine("backups", "configs", "20261202-081400-118", "settings.json"), "{}");
        Write(Path.Combine("backups", "skills", "20261130-174000-001", "draft-skill", "SKILL.md"), "x");
        Write(Path.Combine("backups", "update-20261210-210300-000", "notes", "SKILL.md"), "y");
        Write(Path.Combine("backups", "settings.v1.json"), "{}");
        Directory.CreateDirectory(Path.Combine(Backups, "config-20261219-100000"));   // a change that stopped before it kept anything
        var file = Write("settings.json", "{}");
        ConfigEditor.Save(file, "{ \"a\": 1 }", ConfigEditor.StampOf(file), _note, Backups);

        var older = ChangeBackups.Older(Backups);
        Assert.Equal(["notes", "settings.json", "draft-skill"], older.Select(o => o.Name));
        Assert.Equal([ChangeKind.SkillUpdate, ChangeKind.Config, ChangeKind.SkillRemove], older.Select(o => o.Kind));
        Assert.Equal(new DateTime(2026, 12, 10, 21, 3, 0, DateTimeKind.Local), older[0].When);
        Assert.True(ChangeBackups.Size(Backups) > 0);
        Assert.Equal(0, ChangeBackups.Size(Path.Combine(_dir, "none")));
    }
}
