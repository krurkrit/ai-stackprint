// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>When Health says that a hook fails or is slow, or that skills are not used.</summary>
public sealed class UseFindingsTests
{
    private static readonly DateOnly _today = new(2026, 12, 27);

    private static HookUse Use(params (int DaysAgo, int Runs, int Failed, long Ms)[] days)
    {
        UseHistory Of(string kind, Func<(int DaysAgo, int Runs, int Failed, long Ms), int> count) => new(_today.AddDays(-89),
            [.. days.Where(d => count(d) > 0).Select(d => new ItemUse(_today.AddDays(-d.DaysAgo), kind, "", "shop", count(d), Time: kind == ItemUse.Hook ? new(d.Ms * d.Runs, d.Runs, d.Ms) : null))], false);
        return new(Of(ItemUse.Hook, d => d.Runs), Of(ItemUse.HookFailed, d => d.Failed), []);
    }

    private static List<HealthIssue> Found(HookUse use, string ev = "Stop") =>
        UseFindings.Hooks(new Dictionary<Hook, HookUse> { [new Hook(ev, null, "a.sh", "command", "f.json") { Apps = ["demo"], Level = "User" }] = use }, _today);

    private static string? Id(HookUse use, string ev = "Stop") => Found(use, ev) is [var one] ? one.Finding.Text.Id : null;

    [Fact]
    public void A_hook_that_fails_every_time_or_often_is_a_warning()
    {
        Assert.Equal("finding.hook.failsAlways", Id(Use((0, 3, 3, 1))));
        Assert.Null(Id(Use((0, 2, 2, 1))));
        Assert.Equal("finding.hook.failsOften", Id(Use((0, 50, 5, 1))));
        Assert.Null(Id(Use((0, 51, 5, 1))));   // under 10 %
        Assert.Null(Id(Use((0, 20, 4, 1))));
        Assert.Null(Id(Use((30, 9, 9, 1))));   // before the period
        Assert.True(Found(Use((0, 3, 3, 1)))[0].Finding.Warning);
    }

    [Fact]
    public void The_warning_goes_once_the_hook_worked_on_the_last_day_it_ran()
    {
        Assert.Null(Id(Use((3, 40, 40, 1), (1, 2, 0, 1))));
        Assert.Equal("finding.hook.failsOften", Id(Use((3, 40, 40, 1), (1, 2, 1, 1))));
    }

    [Fact]
    public void Runs_the_log_does_not_name_are_said_or_give_nothing()
    {
        ItemUse[] unnamed = [new(_today, ItemUse.Hook, "", "shop", 9)];
        Assert.Equal("finding.hook.failsAlways.named", Id(Use((0, 3, 3, 1)) with { Unnamed = unnamed }));
        Assert.Null(Id(Use() with { Unnamed = unnamed }));
        Assert.Null(Id(HookUse.Unknown));
    }

    [Fact]
    public void A_slow_hook_is_a_guideline_sooner_on_tool_calls()
    {
        Assert.Equal("finding.hook.slow.beforeTool", Id(Use((0, 10, 0, 1000)), "PreToolUse"));
        Assert.Null(Id(Use((0, 9, 0, 1000)), "PreToolUse"));
        Assert.Null(Id(Use((0, 10, 0, 4999))));
        Assert.Equal("finding.hook.slow", Id(Use((0, 10, 0, 5000))));
        Assert.Equal([true, false], Found(Use((0, 10, 10, 2000)), "PostToolUse").Select(i => i.Finding.Warning));   // both
    }

    [Fact]
    public void Unused_skills_are_one_row_per_app()
    {
        static Item Skill(string name, string app, string? plugin = null) => new("Skill", name, "Works with files of this kind", app, "User", Path.Combine("skills", name, "SKILL.md")) { App = app, Plugin = plugin, Invokers = ["Agent"] };
        var none = new UseHistory(_today.AddDays(-89), [], false);
        var skills = new Dictionary<Item, UseHistory>
        {
            [Skill("a", "one")] = none,
            [Skill("b", "one")] = none,
            [Skill("c", "two")] = none,
            [Skill("d", "one", "kit@market")] = none,
            [Skill("e", "one")] = none with { Uses = [new(_today, ItemUse.Skill, "e", "shop", 1)] },
            [Skill("f", "quiet")] = UseHistory.Unknown
        };
        var found = UseFindings.Skills(skills, _today, _ => _today.AddDays(-60));
        Assert.Equal([("one", 2), ("two", 1)], found.Select(i => (i.App, i.Items.Count)));
        Assert.All(found, i => Assert.False(i.Finding.Warning));
        Assert.Empty(UseFindings.Skills(skills, _today, _ => _today.AddDays(-5)));   // just installed
    }

    [Fact]
    public void Unused_servers_are_one_row_per_app_without_those_that_are_shared_or_off()
    {
        var none = new UseHistory(_today.AddDays(-89), [], false);
        static McpServer Server(string name, string app = "one") => new(name, "x", "f.json", null, false) { Apps = [app] };
        var servers = new Dictionary<McpServer, UseHistory>
        {
            [Server("kit") with { Plugin = "kit@market" }] = none,
            [Server("new") with { Plugin = "new@market" }] = none,
            [Server("a")] = none,
            [Server("b", "two")] = none,
            [Server("off") with { Off = true }] = none,
            [Server("team") with { Level = "Project", Project = "/work" }] = none,
            [Server("mine") with { Level = "Local", LevelLabel = "Local (user file)", Project = "/work" }] = none,
            [Server("used")] = none with { Uses = [new(_today, ItemUse.Server, "used/x", "shop", 1)] },
            [Server("quiet")] = UseHistory.Unknown,
            [Server("short")] = none with { From = _today.AddDays(-80) }
        };
        var found = UseFindings.Servers(servers, _today, s => _today.AddDays(s.Name == "new" ? -5 : -60));
        Assert.Equal(["a", "mine", "kit"], found.Single(i => i.App == "one").Servers.Select(s => s.Name));   // a plugin's last
        Assert.Equal(["b"], found.Single(i => i.App == "two").Servers.Select(s => s.Name));
    }

    [Fact]
    public void Unused_plugins_leave_out_those_that_work_without_a_trace()
    {
        var none = new UseHistory(_today.AddDays(-89), [], false);
        static Item Plugin(string name, params string[] provides) => new("Plugin", name, "", "", "User", "p") { App = "one", Provides = provides };
        var plugins = new Dictionary<Item, UseHistory>
        {
            [Plugin("a", "skills")] = none,
            [Plugin("hooked", "skills", "hooks")] = none,
            [Plugin("lsp", "skills", "lsp")] = none,
            [Plugin("shared", "skills") with { Scope = "project" }] = none,
            [Plugin("other", "skills") with { App = "two" }] = none
        };
        static AppDefinition? App(string id) => id == "one" ? new() { PluginCommands = new() { Remove = ["one"] } } : new();
        Assert.Equal(["a"], Assert.Single(UseFindings.Plugins(plugins, _today, _ => _today.AddDays(-60), App)).Items.Select(i => i.Name));
        Assert.Empty(UseFindings.Plugins(plugins, _today, _ => _today.AddDays(-5), App));
    }
}
