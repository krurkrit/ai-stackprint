// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Removing MCP servers: by the app's own command, or out of a JSON file; and which are left alone.</summary>
public sealed class ServerRemovalTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("server-removal-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private string File_ => Path.Combine(_dir, "mcp.json");
    private string Backups => Path.Combine(_dir, "backups");

    private const string Config = """
        {
          // mine
          "mcpServers": {
            "one": { "command": "one.exe" },
            "two": {
              "command": "two.exe",
              "env": { "API_KEY": "sk-abcdefghijklmnopqrstuvwxyz123456" }
            },
            "three": { "url": "https://three.example/mcp" }
          }
        }
        """;

    private List<McpServer> Write(string text = Config)
    {
        File.WriteAllText(File_, text);
        return [.. McpServers.InFile(File_).Select(s => s with { Apps = ["demo"] })];
    }

    private AppDefinition App(bool command = true) => new() { Id = "demo", Name = "Demo", ServerCommands = command ? new() { File = File_, Remove = ["demo", "mcp", "remove", "{server}", "--scope", "{scope}"] } : null };

    private ServerRemoval.Change? Plan(params McpServer[] servers)
    {
        var (text, stamp) = ServerRemoval.Read(File_);
        return ServerRemoval.Plan(File_, text, stamp, servers);
    }

    [Theory]
    [InlineData("one", 1)]
    [InlineData("two", 4)]
    [InlineData("three", 1)]
    [InlineData("one,two", 5)]
    [InlineData("two,three", 5)]
    [InlineData("three,one", 2)]
    [InlineData("one,two,three", 6)]
    public void Only_the_ticked_servers_leave_the_file(string names, int removed)
    {
        var all = Write();
        var gone = names.Split(',');
        var change = Plan([.. gone.Select(n => all.Single(s => s.Name == n))])!;
        Assert.Equal(removed, change.Removed);
        ServerRemoval.Apply(change, all, "Demo", Backups);
        Assert.Equal(all.Select(s => s.Name).Except(gone), McpServers.InFile(File_).Select(s => s.Name));
        Assert.Contains("// mine", File.ReadAllText(File_), StringComparison.Ordinal);
    }

    [Fact]
    public void The_lines_shown_are_those_of_the_file_with_secrets_hidden()
    {
        var all = Write();
        var lines = Plan(all[0], all[2])!.Lines;
        Assert.Equal([4, 8, 9], lines.Where(l => l.Kind == '-').Select(l => l.Number!.Value));   // line 8 loses its comma
        Assert.Equal("    }", Assert.Single(lines, l => l.Kind == '+').Text);
        Assert.DoesNotContain(Plan(all[1])!.Lines, l => l.Text.Contains("sk-abc", StringComparison.Ordinal));
    }

    [Fact]
    public void A_server_that_changed_since_the_scan_is_not_touched()
    {
        var all = Write();
        Write(Config.Replace("one.exe", "other.exe", StringComparison.Ordinal));
        Assert.Null(Plan(all[0]));
        Assert.NotNull(Plan(all[2]));
    }

    [Fact]
    public async Task The_command_runs_after_a_copy_and_is_recorded_once_the_server_is_gone()
    {
        var one = Write()[0];
        List<string>? ran = null;
        var (code, _) = await ServerRemoval.Run(one, App(), (c, _) =>
        {
            ran = c;
            Write(Config.Replace("\"one\": { \"command\": \"one.exe\" },", "", StringComparison.Ordinal));
            return Task.FromResult((0, Phrase.Raw("ok")));
        }, Backups);
        Assert.Equal(0, code);
        Assert.Equal(["demo", "mcp", "remove", "one", "--scope", "user"], ran!);
        var record = Assert.Single(ChangeBackups.List(Backups));
        Assert.Equal((ChangeKind.ServerRemove, "one"), (record.Kind, record.Item));
        Assert.Equal(Config, File.ReadAllText(Path.Combine(record.Folder, record.Entries[0].Copy!)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]   // it said yes, but the server is still there
    public async Task A_command_that_did_not_remove_it_fails_and_leaves_no_backup(int says)
    {
        var (code, _) = await ServerRemoval.Run(Write()[0], App(), (_, _) => Task.FromResult((says, Phrase.Raw("no"))), Backups);
        Assert.NotEqual(0, code);
        Assert.Empty(Directory.GetDirectories(Backups));
    }

    [Fact]
    public void What_can_be_removed_and_how()
    {
        var one = Write()[0];
        Assert.Equal(ServerRemoval.Way.Command, ServerRemoval.WayOf(one, App()));
        Assert.Equal(ServerRemoval.Way.Lines, ServerRemoval.WayOf(one, App(false)));
        Assert.Equal(ServerRemoval.Way.None, ServerRemoval.WayOf(one, null));
        Assert.Equal(ServerRemoval.Way.None, ServerRemoval.WayOf(one with { Name = "a & calc" }, App()));
        Assert.Equal(ServerRemoval.Way.None, ServerRemoval.WayOf(one with { Name = "--all" }, App()));
        Assert.Equal(ServerRemoval.Way.None, ServerRemoval.WayOf(one with { Plugin = "kit" }, App()));
        Assert.Equal(ServerRemoval.Way.None, ServerRemoval.WayOf(one with { Level = "Project" }, App()));
        Assert.Equal(ServerRemoval.Way.None, ServerRemoval.WayOf(one with { Level = "System" }, App()));
        var local = one with { Level = "Local", LevelLabel = "Local (user file)", Project = _dir };
        Assert.Equal("local", ServerRemoval.Command(local, App())[^1]);
        Assert.Equal(ServerRemoval.Way.None, ServerRemoval.WayOf(local with { Project = Path.Combine(_dir, "gone") }, App()));
        var written = App(false);
        written.Configs.Add(new() { Path = File_, AppWritten = true });
        Assert.Equal(ServerRemoval.Way.None, ServerRemoval.WayOf(one, written));
    }

    [Fact]
    public void Claude_Code_and_Codex_have_a_command_for_their_file()
    {
        var defs = AppCatalog.BuiltIn();
        foreach (var id in new[] { "claude-code", "codex-cli" })
        {
            var d = defs.Single(a => a.Id == id);
            var commands = d.ServerCommands!;
            Assert.Contains(d.Configs, c => c.Path == commands.File);
            Assert.Contains("{server}", commands.Remove);
        }
    }
}
