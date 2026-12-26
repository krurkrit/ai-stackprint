// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>What the Dashboard's Updates card counts and says: each thing once, apps first, then plugins, then skills.</summary>
public sealed class UpdateSummaryTests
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
}
