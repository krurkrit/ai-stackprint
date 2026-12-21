// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>update.log: one line per update step, only versions and error text, and never without end.</summary>
public sealed class UpdateLogTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("update-log-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private string[] Lines() => File.ReadAllLines(Path.Combine(_dir, "update.log"));

    [Fact]
    public void Each_step_is_a_line_with_the_running_version_and_a_failure_adds_its_type_and_message()
    {
        UpdateLog.Write("Downloaded 0.8.1", null, _dir);
        UpdateLog.Write("Could not start the updater for 0.8.1", new InvalidOperationException("line one\nline two"), _dir);
        var lines = Lines();
        Assert.Equal(2, lines.Length);
        Assert.Contains($"· v{UpdateCheck.Label} · Downloaded 0.8.1", lines[0], StringComparison.Ordinal);
        Assert.EndsWith("· InvalidOperationException: line one line two", lines[1], StringComparison.Ordinal);   // one line, whatever the message holds
    }

    [Fact]
    public void The_log_starts_over_when_it_grows_past_its_limit()
    {
        File.WriteAllText(Path.Combine(_dir, "update.log"), new string('x', 129 * 1024));
        UpdateLog.Write("Found 0.8.2", null, _dir);
        Assert.Single(Lines());
    }

    [Fact]
    public void An_unwritable_folder_does_not_stop_the_update()
    {
        var file = Path.Combine(_dir, "not-a-folder");
        File.WriteAllText(file, "");
        var thrown = Record.Exception(() => UpdateLog.Write("Found 0.8.2", null, file));   // a file where the folder should be
        Assert.Null(thrown);
    }
}
