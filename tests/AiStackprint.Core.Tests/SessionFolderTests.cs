// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class SessionFolderTests : IDisposable
{
    private readonly string _tmp = Directory.CreateTempSubdirectory("aifolder-").FullName;
    public void Dispose() => Directory.Delete(_tmp, true);

    private LogFile Log(string name, string line, string? project = null)
    {
        var path = Path.Combine(_tmp, name);
        File.WriteAllText(path, "{\"type\":\"summary\"}\n" + line + "\n");
        return new("app", "Sessions", path, 1, DateTime.Now, project);
    }

    private static string Claude(string cwd) => JsonSerializer.Serialize(new { type = "user", cwd });

    [Fact]
    public void A_log_that_named_no_folder_is_asked_again_once_it_has_grown()
    {
        var log = Log("late.jsonl", "{}");
        Assert.Null(SessionFolder.Of(log));
        var folder = Path.Combine(PathUtil.Home, "work", "late");
        File.AppendAllText(log.Path, Claude(folder) + "\n");

        Assert.Equal(folder, SessionFolder.Of(log with { Size = new FileInfo(log.Path).Length }));
    }

    [Fact]
    public void The_folder_the_session_ran_in_is_its_project()
    {
        var folder = Path.Combine(PathUtil.Home, "work", "shop");

        Assert.Equal(folder, SessionFolder.Of(Log("a.jsonl", Claude(folder))));
        Assert.Equal(folder, SessionFolder.Of(Log("b.jsonl", JsonSerializer.Serialize(new { type = "session_meta", payload = new { cwd = folder } }))));
        Assert.Equal(folder, SessionFolder.Of(Log("c.jsonl", Claude(Path.Combine(folder, ".claude", "worktrees", "fix-1")))));
        Assert.Equal("set", SessionFolder.Of(Log("d.jsonl", Claude(folder), "set")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Documents/Codex/2026-12-14/new-chat")]
    [InlineData("AppData/Roaming/Claude/scratch-workspaces/a/b/scratch-1")]
    public void A_session_in_no_project_is_a_chat(string under) =>
        Assert.Equal(SessionFolder.Chat, SessionFolder.Of(Log("chat.jsonl", Claude(Path.Combine(PathUtil.Home, under)))));

    [Fact]
    public void A_log_that_says_no_folder_has_none()
    {
        Assert.Null(SessionFolder.Of(Log("app.log", "started")));
        Assert.Null(SessionFolder.Of(Log("empty.jsonl", "{}")));
    }
}
