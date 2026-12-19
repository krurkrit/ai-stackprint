// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>What the Dashboard's Updates card counts and says: each thing once, apps first, then plugins, then skills.</summary>
public sealed class UpdateSummaryTests
{
    private static readonly DateTime _at = new(2026, 12, 19, 9, 12, 0, DateTimeKind.Utc);

    private static UpdateItem App(string name, string status = UpdateStatus.Available) => new("App", name, name, name.ToLowerInvariant(), "1.0", "1.1", status, status == UpdateStatus.Unknown ? "its version is not recorded" : null);

    private static UpdateItem Plugin(string name, string status = UpdateStatus.Available) =>
        new("Plugin", name, name, "claude-code", "1.0", "1.1", status, status == UpdateStatus.Unknown ? "the marketplace pins no version" : null);

    private static UpdateItem Skill(string folder, string app, string status = UpdateStatus.Available) =>
        new("Skill", folder, Path.GetFileName(folder), app, "a1b2c3d", "e4f5a6b", status, status == UpdateStatus.Unknown ? "only GitHub remotes are asked" : null);

    private static UpdateReport Report(params UpdateItem[] items) => new(_at, new()
    {
        ["npm"] = new(_at, true, "", [.. items.Where(i => i.Kind == "App")]),
        ["marketplace"] = new(_at, true, "", [.. items.Where(i => i.Kind == "Plugin")]),
        ["git"] = new(_at, true, "", [.. items.Where(i => i.Kind == "Skill")]),
    });

    [Fact]
    public void Each_thing_counts_once_and_the_kinds_add_up_to_the_number_of_updates()
    {
        var r = Report(App("Gemini CLI"), App("Claude Code"), App("Codex CLI", UpdateStatus.UpToDate), Plugin("pdf-tools@mk"), Plugin("git-helper@mk"),
            Skill("/s/deploy", "claude-code"), Skill("/s/deploy", "codex-cli"));   // one skill folder two apps read

        var available = UpdateSummary.Of(r, UpdateStatus.Available);

        Assert.Equal([("App", 2), ("Plugin", 2), ("Skill", 1)], UpdateSummary.ByKind(available));
        Assert.Equal(r.Available, UpdateSummary.ByKind(available).Sum(k => k.Count));
        Assert.Equal(["Claude Code", "Gemini CLI", "git-helper@mk", "pdf-tools@mk", "deploy"], available.Select(i => i.Name));   // apps, plugins, skills, each by name
    }

    [Fact]
    public void A_kind_with_nothing_is_left_out()
    {
        var r = Report(Plugin("pdf-tools@mk"), App("Claude Code", UpdateStatus.UpToDate));

        Assert.Equal([("Plugin", 1)], UpdateSummary.ByKind(UpdateSummary.Of(r, UpdateStatus.Available)));
        Assert.Empty(UpdateSummary.Of(Report(App("Claude Code", UpdateStatus.UpToDate)), UpdateStatus.Available));
    }

    [Fact]
    public void More_says_how_many_are_left_by_kind()
    {
        var seven = UpdateSummary.Of(Report(App("A"), App("B"), Plugin("c"), Plugin("d"), Plugin("e"), Plugin("f"), Skill("/s/g", "claude-code")), UpdateStatus.Available);
        var six = UpdateSummary.Of(Report(App("A"), App("B"), Plugin("c"), Plugin("d"), Plugin("e"), Plugin("f")), UpdateStatus.Available);
        var seven2 = UpdateSummary.Of(Report(App("A"), Plugin("c"), Plugin("d"), Plugin("e"), Plugin("f"), Plugin("g"), Plugin("h")), UpdateStatus.Available);

        Assert.Equal("… and 2 more: 1 plugin, 1 skill", UpdateSummary.More(seven, 5));
        Assert.Equal("… and 1 more plugin", UpdateSummary.More(six, 5));
        Assert.Equal("… and 2 more plugins", UpdateSummary.More(seven2, 5));
        Assert.Null(UpdateSummary.More(six, 6));
    }

    [Fact]
    public void What_cannot_be_checked_is_counted_by_kind_with_each_reason()
    {
        var r = Report(App("Claude Code"), Plugin("pdf-tools@mk", UpdateStatus.Unknown), Plugin("notes@mk", UpdateStatus.Unknown), Skill("/s/lab", "claude-code", UpdateStatus.Unknown));
        var unknown = UpdateSummary.Of(r, UpdateStatus.Unknown);

        Assert.Equal("3 cannot be checked: 2 plugins, 1 skill.", UpdateSummary.CannotCheck(unknown));
        Assert.Equal("2 plugins cannot be checked.", UpdateSummary.CannotCheck([.. unknown.Where(i => i.Kind == "Plugin")]));
        Assert.Null(UpdateSummary.CannotCheck(UpdateSummary.Of(r, UpdateStatus.UpToDate)));
        Assert.Equal("notes@mk (plugin): the marketplace pins no version\npdf-tools@mk (plugin): the marketplace pins no version\nlab (skill): only GitHub remotes are asked", UpdateSummary.Why(unknown));
        Assert.Equal("notes@mk (plugin): the marketplace pins no version\n… and 2 more", UpdateSummary.Why(unknown, 1));
    }
}
