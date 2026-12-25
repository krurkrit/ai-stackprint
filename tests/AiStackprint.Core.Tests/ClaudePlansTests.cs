// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Claude Code's plans: found through the sessions that name them.</summary>
public sealed class ClaudePlansTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("plans-").FullName;
    private string Plans => Path.Combine(_dir, "plans");

    public ClaudePlansTests() => Directory.CreateDirectory(Plans);

    public void Dispose() => Directory.Delete(_dir, true);

    private void Plan(string name, string text, int daysAgo)
    {
        var path = Path.Combine(Plans, name);
        File.WriteAllText(path, text);
        File.SetLastWriteTime(path, DateTime.Now.AddDays(-daysAgo));
    }

    private string Log(string name, params string[] lines)
    {
        var path = Path.Combine(_dir, name);
        File.WriteAllLines(path, lines);
        return path;
    }

    private List<ClaudePlan> Read(params string[] logs) => ClaudePlans.Read(Plans, logs, TestContext.Current.CancellationToken);

    [Fact]
    public void A_plan_belongs_to_the_first_session_that_names_it()
    {
        Plan("calm-red-fox.md", "Intro\n\n# Cart totals\n\nText\n", 3);
        Plan("calm-red-fox-agent-a1b2.md", "No heading\n", 1);
        Plan("big-blue-sky.md", "# Tax rules\n", 2);
        Plan("other-project.md", "# Not of these sessions\n", 0);
        var first = Log("1.jsonl", """{"type":"user","slug":"calm-red-fox"}""");
        var second = Log("2.jsonl", """{"type":"user","slug":"calm-red-fox"}""", """{"type":"attachment","attachment":{"planFilePath":"C:\\Users\\me\\.claude\\plans\\big-blue-sky.md"}}""");

        var plans = Read(first, second);
        Assert.Equal(["calm-red-fox-agent-a1b2.md", "Tax rules", "Cart totals"], plans.Select(p => p.Title));
        Assert.Equal([first, second, first], plans.Select(p => p.Session));
    }

    [Fact]
    public void A_plan_only_talked_about_does_not_count_and_a_changed_log_is_read_again()
    {
        Plan("calm-red-fox.md", "# Cart totals\n", 0);
        var log = Log("1.jsonl", """{"type":"user","message":{"content":"look at \"slug\":\"calm-red-fox\""}}""");
        Assert.Empty(Read(log));
        File.AppendAllText(log, """{"type":"user","slug":"calm-red-fox"}""" + "\n");
        Assert.Single(Read(log));
    }

    [Fact]
    public void Nothing_without_plans_or_the_folder()
    {
        Assert.False(ClaudePlans.Any(Plans));
        Assert.False(ClaudePlans.Any(Path.Combine(_dir, "none")));
        Assert.Empty(Read(Path.Combine(_dir, "gone.jsonl")));
    }
}
