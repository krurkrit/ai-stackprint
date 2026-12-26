// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The command that continues a session: only when it would work, with the folder quoted.</summary>
public sealed class SessionResumeTests : IDisposable
{
    private const string Id = "7ebf27f9-0c5b-4b6e-9d0a-1f2e3d4c5b6a";
    private static readonly AppDefinition _claude = new() { Id = "claude-code", Resume = "claude --resume {id}" };
    private readonly string _dir = Directory.CreateTempSubdirectory("resume-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private static ProjectSession Session(string? folder, string file = Id + ".jsonl", string? account = null) =>
        new("claude-code", Path.Combine("logs", file), folder, account, DateTime.Now, DateTime.Now, 1, [], []);

    [Fact]
    public void The_id_is_the_guid_at_the_end_of_the_logs_name()
    {
        Assert.Equal(Id, SessionResume.Id(Id + ".jsonl"));
        Assert.Equal(Id, SessionResume.Id($"rollout-2026-12-26T10-00-00-{Id}.jsonl"));
        Assert.Null(SessionResume.Id("agent-12.jsonl"));
        Assert.Null(SessionResume.Id("x" + Id + ".jsonl"));
    }

    [Fact]
    public void The_command_goes_to_the_starting_folder_first()
    {
        Assert.Equal($"cd '{_dir}'; claude --resume {Id}", SessionResume.Command(Session(_dir), _claude));
    }

    [Fact]
    public void An_accounts_session_names_its_folder_first()
    {
        var account = new AppDefinition { Id = "claude-code@work", Resume = _claude.Resume, AccountOf = "claude-code", AccountFolder = "/it's", Home = new() { Path = "~/.claude", Variable = "CLAUDE_CONFIG_DIR" } };
        var set = OperatingSystem.IsWindows() ? "$env:CLAUDE_CONFIG_DIR = '/it''s'; " : "export CLAUDE_CONFIG_DIR='/it'\\''s'; ";

        Assert.Equal($"{set}cd '{_dir}'; claude --resume {Id}", SessionResume.Command(Session(_dir), account));
    }

    [Fact]
    public void No_command_when_it_would_not_work()
    {
        Assert.Null(SessionResume.Command(Session(Path.Combine(_dir, "gone")), _claude));
        Assert.Null(SessionResume.Command(Session(null), _claude));
        Assert.Null(SessionResume.Command(Session(_dir, account: "work"), _claude));
        Assert.Null(SessionResume.Command(Session(_dir, "session.jsonl"), _claude));
        Assert.Null(SessionResume.Command(Session(_dir), new AppDefinition()));
    }

    [Theory]
    [InlineData("/a/it's; rm -rf $HOME", false, "'/a/it'\\''s; rm -rf $HOME'")]
    [InlineData("C:\\it's $(x)", true, "'C:\\it''s $(x)'")]
    [InlineData("C:\\it\u2019s", true, "'C:\\it\u2019\u2019s'")]   // PowerShell ends a string at a curly quote too
    public void Nothing_in_the_folders_name_can_end_the_quotes(string folder, bool powerShell, string expected) =>
        Assert.Equal(expected, SessionResume.Quoted(folder, powerShell));

    [Fact]
    public void Claude_Code_and_Codex_have_a_resume_command()
    {
        var defs = AppCatalog.BuiltIn();
        Assert.All(["claude-code", "codex-cli"], id => Assert.Contains("{id}", defs.Single(d => d.Id == id).Resume));
    }
}
