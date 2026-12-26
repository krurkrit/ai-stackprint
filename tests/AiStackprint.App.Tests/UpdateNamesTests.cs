// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>What the update check found, in words (<see cref="UpdateNames"/>).</summary>
public class UpdateNamesTests
{
    private static readonly DateTime _at = new(2026, 12, 19, 9, 12, 0, DateTimeKind.Utc);

    private static UpdateItem App(string name, string status = UpdateStatus.Available) => new("App", name, name, name.ToLowerInvariant(), "1.0", "1.1", status, status == UpdateStatus.Unknown ? Phrase.Raw("its version is not recorded") : null);

    private static UpdateItem Plugin(string name, string status = UpdateStatus.Available) =>
        new("Plugin", name, name, "claude-code", "1.0", "1.1", status, status == UpdateStatus.Unknown ? Phrase.Raw("the marketplace pins no version") : null);

    private static UpdateItem Skill(string folder, string app, string status = UpdateStatus.Available) =>
        new("Skill", folder, Path.GetFileName(folder), app, "a1b2c3d", "e4f5a6b", status, status == UpdateStatus.Unknown ? Phrase.Raw("only GitHub remotes are asked") : null);

    private static UpdateReport Report(params UpdateItem[] items) => new(_at, new()
    {
        ["npm"] = new(_at, true, Phrase.Raw(""), [.. items.Where(i => i.Kind == "App")]),
        ["marketplace"] = new(_at, true, Phrase.Raw(""), [.. items.Where(i => i.Kind == "Plugin")]),
        ["git"] = new(_at, true, Phrase.Raw(""), [.. items.Where(i => i.Kind == "Skill")]),
    });

    [Fact]
    public void More_says_how_many_are_left_by_kind()
    {
        var seven = UpdateSummary.Of(Report(App("A"), App("B"), Plugin("c"), Plugin("d"), Plugin("e"), Plugin("f"), Skill("/s/g", "claude-code")), UpdateStatus.Available);
        var six = UpdateSummary.Of(Report(App("A"), App("B"), Plugin("c"), Plugin("d"), Plugin("e"), Plugin("f")), UpdateStatus.Available);
        var seven2 = UpdateSummary.Of(Report(App("A"), Plugin("c"), Plugin("d"), Plugin("e"), Plugin("f"), Plugin("g"), Plugin("h")), UpdateStatus.Available);

        Assert.Equal("… and 2 more: 1 plugin, 1 skill", UpdateNames.More(seven, 5));
        Assert.Equal("… and 1 more plugin", UpdateNames.More(six, 5));
        Assert.Equal("… and 2 more plugins", UpdateNames.More(seven2, 5));
        Assert.Null(UpdateNames.More(six, 6));
    }

    [Fact]
    public void What_cannot_be_checked_is_counted_by_kind_with_each_reason()
    {
        var r = Report(App("Claude Code"), Plugin("pdf-tools@mk", UpdateStatus.Unknown), Plugin("notes@mk", UpdateStatus.Unknown), Skill("/s/lab", "claude-code", UpdateStatus.Unknown));
        var unknown = UpdateSummary.Of(r, UpdateStatus.Unknown);

        Assert.Equal("3 cannot be checked: 2 plugins, 1 skill.", UpdateNames.CannotCheck(unknown));
        Assert.Equal("2 plugins cannot be checked.", UpdateNames.CannotCheck([.. unknown.Where(i => i.Kind == "Plugin")]));
        Assert.Null(UpdateNames.CannotCheck(UpdateSummary.Of(r, UpdateStatus.UpToDate)));
        Assert.Equal("notes@mk (Plugin): the marketplace pins no version\npdf-tools@mk (Plugin): the marketplace pins no version\nlab (Skill): only GitHub remotes are asked", UpdateNames.Why(unknown));
        Assert.Equal("notes@mk (Plugin): the marketplace pins no version\n… and 2 more", UpdateNames.Why(unknown, 1));
    }
}
