// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class LiveSessionsTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("live-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private LogFile Log(DateTime modified)
    {
        var path = Path.Combine(_dir, "s.jsonl");
        File.WriteAllText(path,
            """{"type":"assistant","timestamp":"2026-12-09T10:00:00Z","cwd":"/w/app","message":{"id":"1","model":"m","usage":{"input_tokens":10,"cache_read_input_tokens":80,"cache_creation_input_tokens":10,"output_tokens":5}}}""" + Environment.NewLine);
        return new("claude-code", "Sessions", path, 1, modified, null, "claude-session");
    }

    [Fact]
    public void A_recent_session_shows_the_tokens_of_its_last_request()
    {
        var now = DateTime.Now;
        var s = Assert.Single(LiveSessions.Find([Log(now)], now));
        Assert.Equal(("app", "m", 100L), (s.Project, s.Model, s.Used));
        Assert.Equal(50, (s with { Window = 200 }).Percent);
    }

    [Fact]
    public void An_old_session_is_not_running() => Assert.Empty(LiveSessions.Find([Log(DateTime.Now.AddHours(-1))], DateTime.Now));
}
