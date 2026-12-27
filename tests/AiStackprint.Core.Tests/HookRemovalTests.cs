// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Taking one hook out of a settings file: the right one, with what it leaves empty, and nothing else.</summary>
public sealed class HookRemovalTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("hook-removal-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private const string Settings = """
        {
          // mine
          "model": "opus",
          "hooks": {
            "Stop": [
              {
                "matcher": "*",
                "hooks": [
                  { "type": "command", "command": "python3 trace.py" }
                ]
              },
              {
                "hooks": [
                  { "type": "command", "command": "notify.sh" },
                  { "type": "command", "command": "log.sh" }
                ]
              }
            ],
            "PreToolUse": [
              { "matcher": "Bash", "hooks": [ { "type": "command", "command": "guard.sh" } ] }
            ]
          }
        }
        """;

    private List<Hook> Write(string text)
    {
        var path = Path.Combine(_dir, "settings.json");
        File.WriteAllText(path, text);
        return All();
    }

    private List<Hook> All() => Hooks.InFile(Path.Combine(_dir, "settings.json"), _dir, _dir);

    private static Hook Of(List<Hook> hooks, string what) => hooks.Single(h => h.What == what);

    [Theory]
    [InlineData("python3 trace.py", 6, "\"matcher\": \"*\"")]   // its group goes
    [InlineData("notify.sh", 1, "notify.sh")]                      // the others of the group stay
    [InlineData("log.sh", 1, "log.sh")]
    [InlineData("guard.sh", 3, "PreToolUse")]                      // the event goes
    public void Only_that_hook_goes_and_what_it_leaves_empty(string what, int lines, string gone)
    {
        var before = Write(Settings);
        var change = HookRemoval.Prepare(Of(before, what))!;
        Assert.Equal(lines, change.Removed);
        Assert.DoesNotContain(gone, change.NewText, StringComparison.Ordinal);
        Assert.Contains("// mine", change.NewText, StringComparison.Ordinal);
        HookRemoval.Apply(change, Of(before, what), "Demo", Path.Combine(_dir, "backups"));
        Assert.Equal(before.Select(h => h.What).Where(w => w != what), All().Select(h => h.What));
    }

    [Fact]
    public void The_preview_shows_the_lines_as_they_are_and_hides_secrets()
    {
        var key = "sk-ant-" + "api03-" + new string('a', 40);
        var hooks = Write(Settings.Replace("notify.sh", "notify.sh " + key, StringComparison.Ordinal));
        var trace = HookRemoval.Prepare(Of(hooks, "python3 trace.py"))!.Lines;
        Assert.Equal((5, ' '), (trace[0].Number, trace[0].Kind));
        Assert.Equal([6, 7, 8, 9, 10, 11], trace.Where(l => l.Kind == '-').Select(l => l.Number!.Value));
        Assert.DoesNotContain(trace, l => l.Kind == '+');

        var log = HookRemoval.Prepare(Of(hooks, "log.sh"))!.Lines;   // the last of its group: the line before loses its comma
        Assert.Single(log, l => l.Kind == '+');
        Assert.DoesNotContain(log, l => l.Text.Contains(key, StringComparison.Ordinal));
    }

    [Fact]
    public void The_backup_puts_it_back_and_a_changed_file_is_refused()
    {
        var hook = Of(Write(Settings), "python3 trace.py");
        var backups = Path.Combine(_dir, "backups");
        var change = HookRemoval.Prepare(hook)!;
        HookRemoval.Apply(change, hook, "Demo", backups);
        var record = Assert.Single(ChangeBackups.List(backups));
        Assert.Contains("Stop hook removed", record.What, StringComparison.Ordinal);
        ChangeBackups.Restore(record, backups);
        Assert.Equal(Settings, File.ReadAllText(hook.File));

        File.AppendAllText(hook.File, "\n");
        Assert.Throws<FileChangedException>(() => HookRemoval.Apply(change, hook, "Demo", backups));
    }

    [Fact]
    public void A_hook_that_is_gone_or_twice_there_is_left_alone()
    {
        var hook = Of(Write(Settings), "log.sh");
        Write("{ \"hooks\": {} }");
        Assert.Null(HookRemoval.Prepare(hook));
        var twice = Write(Settings.Replace("notify.sh", "log.sh", StringComparison.Ordinal));
        Assert.Null(HookRemoval.Prepare(hook));
        Assert.DoesNotContain(twice, h => h.What == "log.sh" && HookRemoval.Offered(h, twice));
        Assert.True(HookRemoval.Offered(Of(twice, "guard.sh"), twice));
        Assert.False(HookRemoval.Offered(Of(twice, "guard.sh") with { Plugin = "kit" }, twice));
        Assert.False(HookRemoval.Offered(Of(twice, "guard.sh") with { Level = "System" }, twice));
    }

    [Fact]
    public void A_flat_list_of_hooks_works_too()   // Cursor's hooks.json
    {
        var hooks = Write("""{ "version": 1, "hooks": { "stop": [ { "command": "a.sh" }, { "command": "b.sh" } ] } }""");
        Assert.Equal("""{ "version": 1, "hooks": { "stop": [ { "command": "b.sh" } ] } }""", HookRemoval.Prepare(Of(hooks, "a.sh"))!.NewText);
    }
}
