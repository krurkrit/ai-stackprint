// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class AppToolkitTests
{
    private static Item I(string app, string kind, string name = "x", string? plugin = null, string level = "User") =>
        new(kind, name, "", "", level, "/p/" + name) { App = app, Plugin = plugin };

    private static McpServer S(string name, params string[] apps) => new(name, "", "f", null, false) { Apps = apps };

    private static AppInfo A(string id, string name) => new(id, name, "Agent", null, true, null);

    private static readonly AppInfo[] _apps = [A("claude", "Claude Code"), A("codex", "Codex"), A("cursor", "Cursor")];

    [Fact]
    public void Counts_per_app_and_kind_the_largest_app_first_and_kinds_in_a_fixed_order()
    {
        var flow = AppToolkit.From(
            [I("codex", "Skill", "a"), I("claude", "Skill", "b"), I("claude", "Skill", "c"), I("claude", "Plugin", "d"), I("claude", "Agent", "e")],
            [S("m", "claude")], _apps);

        Assert.Equal(["Claude Code", "Codex"], flow.Apps.Select(a => a.Name));
        Assert.Equal([5, 1], flow.Apps.Select(a => a.Count));
        Assert.Equal(["Plugins", "Skills", "Agents", "Servers"], flow.Kinds.Select(k => k.Name));
        Assert.Equal([1, 3, 1, 1], flow.Kinds.Select(k => k.Count));
        Assert.Contains(new ToolkitRibbon(0, "Skill", 2), flow.Ribbons);
        Assert.Contains(new ToolkitRibbon(1, "Skill", 1), flow.Ribbons);
        Assert.DoesNotContain(flow.Ribbons, r => r.Kind == "Command");
    }

    [Fact]
    public void A_skill_inside_a_plugin_counts_once_under_skills_and_the_plugin_counts_as_a_plugin()
    {
        var flow = AppToolkit.From([I("claude", "Plugin", "p"), I("claude", "Skill", "s", "p"), I("claude", "Command", "c", "p")], [], _apps);

        Assert.Equal([1, 1, 1], flow.Kinds.Select(k => k.Count));
        Assert.Equal(3, flow.Apps[0].Count);
    }

    [Fact]
    public void A_server_used_by_two_apps_has_a_ribbon_to_each_and_counts_once()
    {
        var flow = AppToolkit.From([], [S("shared", "claude", "codex"), S("mine", "claude")], _apps);

        var servers = Assert.Single(flow.Kinds);
        Assert.Equal(2, servers.Count);
        Assert.Equal([2, 1], flow.Ribbons.Select(r => r.Count));
        Assert.True(flow.Shared("Server"));
    }

    [Fact]
    public void Servers_that_no_app_uses_are_not_drawn_and_the_same_app_twice_counts_once()
    {
        var flow = AppToolkit.From([], [S("none"), S("twice", "claude", "claude")], _apps);

        Assert.Equal(1, Assert.Single(flow.Kinds).Count);
        Assert.Equal(1, Assert.Single(flow.Ribbons).Count);
        Assert.False(flow.Shared("Server"));
    }

    [Fact]
    public void Apps_past_the_sixth_fold_into_Other_apps_with_their_counts_summed_per_kind()
    {
        var apps = Enumerable.Range(1, 9).Select(n => A("a" + n, "App " + n)).ToArray();
        var items = Enumerable.Range(1, 9).SelectMany(n => Enumerable.Range(0, 10 - n).Select(k => I("a" + n, k % 2 == 0 ? "Skill" : "Plugin", $"i{n}-{k}"))).ToList();

        var flow = AppToolkit.From(items, [], apps);

        Assert.Equal(7, flow.Apps.Count);
        Assert.Equal("App 1", flow.Apps[0].Name);
        var other = flow.Apps[^1];
        Assert.Null(other.Id);
        Assert.Equal("Others", other.Name);
        Assert.Equal(3, other.Folded);
        Assert.Equal(3 + 2 + 1, other.Count);   // apps 7, 8 and 9 have 3, 2 and 1 items
        Assert.Equal(other.Count, flow.Ribbons.Where(r => r.AppIndex == 6).Sum(r => r.Count));
        Assert.Equal(items.Count, flow.Kinds.Sum(k => k.Count));
    }

    [Fact]
    public void Exactly_six_apps_are_all_shown_and_ties_are_ordered_by_name()
    {
        var apps = Enumerable.Range(1, 6).Select(n => A("a" + n, "App " + (7 - n))).ToArray();
        var flow = AppToolkit.From(apps.Select(a => I(a.Id, "Skill")), [], apps);

        Assert.Equal(6, flow.Apps.Count);
        Assert.DoesNotContain(flow.Apps, a => a.Id == null);
        Assert.Equal(["App 1", "App 2", "App 3", "App 4", "App 5", "App 6"], flow.Apps.Select(a => a.Name));
    }

    [Fact]
    public void Other_kinds_rows_without_an_app_and_apps_not_in_the_list_are_handled()
    {
        var flow = AppToolkit.From([I("claude", "Config"), I("claude", "Hook"), I("", "Skill"), I("unknown", "Skill")], [], _apps);

        var app = Assert.Single(flow.Apps);
        Assert.Equal("unknown", app.Name);   // no AppInfo: the id stands in for the name
        Assert.Equal(1, app.Count);
    }

    [Fact]
    public void Nothing_to_draw_is_empty()
    {
        var flow = AppToolkit.From([], [], _apps);

        Assert.True(flow.Empty);
        Assert.Empty(flow.Apps);
        Assert.Empty(flow.Kinds);
    }

    [Fact]
    public void Each_kind_flows_on_to_the_levels_its_items_live_at_and_a_shared_server_counts_once()
    {
        var flow = AppToolkit.From(
            [I("claude", "Skill", "a", level: "Project"), I("codex", "Skill", "b", level: "Project"), I("claude", "Skill", "c"), I("claude", "Plugin", "p", level: "System")],
            [S("shared", "claude", "codex") with { Level = "Local" }, S("none") with { Level = "System" }], _apps);

        Assert.Equal(["System", "Local", "Project", "User"], flow.Levels.Select(l => l.Name));
        Assert.Equal([1, 1, 2, 1], flow.Levels.Select(l => l.Count));
        Assert.Equal([new ToolkitPlace("Plugin", "System", 1), new ToolkitPlace("Skill", "Project", 2), new ToolkitPlace("Skill", "User", 1), new ToolkitPlace("Server", "Local", 1)], flow.Places);
        Assert.All(flow.Kinds, k => Assert.Equal(k.Count, flow.Places.Where(p => p.Kind == k.Id).Sum(p => p.Count)));   // a kind's total leaves it again
    }
}
