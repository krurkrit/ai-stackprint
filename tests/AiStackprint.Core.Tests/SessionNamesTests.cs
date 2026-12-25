// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

[Collection("Environment")]   // it changes the home folder of every test: not while others run
public sealed class SessionNamesTests : IDisposable
{
    private readonly string _home = Directory.CreateTempSubdirectory("ainames-").FullName;

    public SessionNamesTests() => PathUtil.UseHome(_home);

    public void Dispose()
    {
        PathUtil.UseHome(TestHome.Root);
        Directory.Delete(_home, true);
    }

    private string Write(string path, params string[] lines)
    {
        var full = Path.Combine(_home, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, string.Join("\n", lines) + "\n");
        return full;
    }

    [Fact]
    public void A_title_of_your_own_wins_over_the_ais_and_the_last_one_counts()
    {
        var log = Write(".claude/projects/p/abc.jsonl",
            """{"type":"ai-title","aiTitle":"From the AI"}""",
            """{"type":"custom-title","customTitle":"First  name"}""",
            """{"type":"custom-title","customTitle":"Second\nname"}""",
            """{"type":"ai-title","aiTitle":"Later from the AI"}""",
            "{ half a line");

        Assert.Equal("Second name", new SessionNames().Of(log));
    }

    [Fact]
    public void A_log_that_grows_is_read_again()
    {
        var log = Write(".claude/projects/p/abc.jsonl", """{"type":"user"}""");
        Assert.Null(new SessionNames().Of(log));

        File.AppendAllText(log, "{\"type\":\"ai-title\",\"aiTitle\":\"Named now\"}\n");

        Assert.Equal("Named now", new SessionNames().Of(log));
    }

    [Fact]
    public void The_desktop_apps_record_is_the_side_menus_name()
    {
        var log = Write(".claude/projects/p/abc.jsonl", """{"type":"ai-title","aiTitle":"From the log"}""");
        var records = Path.Combine(PathUtil.SystemFolder(Environment.SpecialFolder.ApplicationData), "Claude", "claude-code-sessions", "a", "b");
        Directory.CreateDirectory(records);
        File.WriteAllText(Path.Combine(records, "local_1.json"), """{"cliSessionId":"abc","title":"In the side menu"}""");
        File.WriteAllText(Path.Combine(records, "local_2.json"), "not json");

        Assert.Equal("In the side menu", new SessionNames().Of(log));
    }

    [Fact]
    public void Codex_names_a_rollout_from_the_index_of_its_home()
    {
        const string Id = "01a272d2-bdbe-7d90-990b-39279043a573";
        Write(".codex/session_index.jsonl",
            $$"""{"id":"{{Id}}","thread_name":"Old name"}""",
            $$"""{"id":"{{Id}}","thread_name":"Fix the build"}""");
        var named = Write($".codex/sessions/2026/12/14/rollout-2026-12-14T11-32-24-{Id}.jsonl", "{}");
        var other = Write(".codex/sessions/2026/12/14/rollout-2026-12-14T11-32-24-01a272d2-0000-0000-0000-000000000000.jsonl", "{}");
        var names = new SessionNames();

        Assert.Equal("Fix the build", names.Of(named));
        Assert.Null(names.Of(other));
    }

    [Theory]
    [InlineData("")]
    [InlineData("logs/app.log")]
    [InlineData(".claude/projects/p/gone.jsonl")]
    public void No_name_for_what_has_none(string path) => Assert.Null(new SessionNames().Of(path.Length == 0 ? path : Path.Combine(_home, path)));
}
