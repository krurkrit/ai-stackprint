// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Go back: which versions are offered, what is copied first, and the version you left is not installed again on its own.</summary>
public sealed class VersionChangeTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("version-change-").FullName;

    public void Dispose() => ChangeBackups.Delete(_dir);

    [Fact]
    public void Only_lower_versions_are_offered_newest_first_each_once()
    {
        var all = new[] { new Version(0, 8, 1), new Version(0, 8, 0), new Version(0, 7, 4), new Version(0, 7, 4), new Version(0, 7, 2, 0), new Version(1, 0) };
        Assert.Equal([new Version(0, 8, 0), new Version(0, 7, 4), new Version(0, 7, 2)], VersionChange.Earlier(all, new Version(0, 8, 1)));
        Assert.Empty(VersionChange.Earlier([new Version(0, 8, 1)], new Version(0, 8, 1)));
    }

    [Fact]
    public void The_settings_and_state_are_copied_and_recorded_before_going_back()
    {
        var settings = Path.Combine(_dir, "settings.json");
        var state = Path.Combine(_dir, "state.json");
        File.WriteAllText(settings, """{ "showWhatsNew": false }""");
        File.WriteAllText(state, """{ "LastRunVersion": "0.8.1" }""");
        var folder = VersionChange.Backup("0.8.1", "0.8.0", new DateTime(2026, 12, 20, 9, 0, 0, DateTimeKind.Local), Path.Combine(_dir, "backups"), [settings, state, Path.Combine(_dir, "missing.json")]);
        Assert.NotNull(folder);
        Assert.StartsWith(ChangeKind.VersionChange, Path.GetFileName(folder), StringComparison.Ordinal);
        var record = Assert.Single(ChangeBackups.List(Path.Combine(_dir, "backups")));
        Assert.Equal((ChangeKind.VersionChange, "0.8.1 → 0.8.0", 2), (record.Kind, record.Item, record.Entries.Count));   // the missing file is left out
        Assert.Equal("""{ "showWhatsNew": false }""", File.ReadAllText(Path.Combine(folder, record.Entries[0].Copy!.Replace('/', Path.DirectorySeparatorChar))));
    }

    [Fact]
    public void Nothing_to_copy_gives_no_backup() => Assert.Null(VersionChange.Backup("0.8.1", "0.8.0", DateTime.Now, Path.Combine(_dir, "backups"), [Path.Combine(_dir, "none.json")]));

    private static UpdateCheck.Release Rel(string v) => new(new Version(v), "https://github.com/krurkrit/ai-stackprint/releases/tag/v" + v);

    [Fact]
    public void The_version_you_went_back_from_is_not_offered_or_downloaded_on_its_own_but_a_newer_one_is()
    {
        Assert.Equal(UpdateCheck.Step.Download, UpdateCheck.Next(Rel("0.8.1"), true, true, null, null));
        Assert.Equal(UpdateCheck.Step.None, UpdateCheck.Next(Rel("0.8.1"), true, true, null, "0.8.1"));
        Assert.Equal(UpdateCheck.Step.None, UpdateCheck.Next(Rel("0.8.1"), false, true, null, "0.8.1"));
        Assert.Equal(UpdateCheck.Step.Download, UpdateCheck.Next(Rel("0.8.2"), true, true, null, "0.8.1"));   // a newer version ends the skip
    }
}
