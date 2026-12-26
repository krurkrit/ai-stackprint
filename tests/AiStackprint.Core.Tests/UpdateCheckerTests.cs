// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class UpdateCheckerTests : IDisposable
{
    private readonly string _tmp = Directory.CreateTempSubdirectory("aiupd-").FullName;
    private string ReportFile => Path.Combine(_tmp, "cache", "updates.json");
    private static readonly UpdateContext _context = new([], [], new HttpClient(), "/home");

    public void Dispose() => Directory.Delete(_tmp, true);

    private sealed class Fake(string id, string? host, Func<IReadOnlyList<UpdateItem>> check) : IUpdateSource
    {
        public int Calls { get; private set; }
        public string Id => id;
        public string? Host => host;
        public Phrase UsedFor => Phrase.Raw(id);

        public Task<IReadOnlyList<UpdateItem>> CheckAsync(UpdateContext context, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(check());
        }
    }

    private static UpdateItem Item(string id, string? installed, string? latest) => new("App", id, id, "app", installed, latest, UpdateStatus.Of(installed, latest));

    private static IReadOnlySet<string> Hosts(params string[] hosts) => hosts.ToHashSet();

    private static readonly DateTime _now = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Only_sources_whose_host_is_allowed_run_and_a_source_without_a_host_always_does()
    {
        var npm = new Fake("npm", "registry.npmjs.org", () => [Item("codex", "0.46.0", "0.47.0")]);
        var vsx = new Fake("vsx", "open-vsx.org", () => [Item("py", "1.0.0", "1.1.0")]);
        var local = new Fake("marketplace", null, () => [Item("git-helper", "1.2.0", "1.3.0")]);

        var report = await UpdateChecker.RunAsync([npm, vsx, local], Hosts("registry.npmjs.org"), _context, UpdateReport.Empty, _now, ReportFile, TestContext.Current.CancellationToken);

        Assert.Equal((1, 0, 1), (npm.Calls, vsx.Calls, local.Calls));   // nothing was asked of open-vsx.org
        Assert.Equal(["marketplace", "npm"], report.Sources.Keys.Order());
        Assert.Equal(2, report.Available);
        Assert.Equal("1 update", report.Sources["npm"].Message.English);
        Assert.Equal(_now, report.CheckedUtc);
    }

    [Fact]
    public async Task A_source_that_fails_keeps_its_last_good_result_and_says_why()
    {
        var before = await UpdateChecker.RunAsync([new Fake("npm", "registry.npmjs.org", () => [Item("codex", "0.46.0", "0.47.0")])], Hosts("registry.npmjs.org"), _context, UpdateReport.Empty, _now.AddDays(-1), ReportFile, TestContext.Current.CancellationToken);
        var down = new Fake("npm", "registry.npmjs.org", () => throw new HttpRequestException("no route"));

        var after = await UpdateChecker.RunAsync([down], Hosts("registry.npmjs.org"), _context, before, _now, ReportFile, TestContext.Current.CancellationToken);

        var npm = after.Sources["npm"];
        Assert.False(npm.Ok);
        Assert.Contains("Could not reach registry.npmjs.org: no route", npm.Message.English, StringComparison.Ordinal);
        Assert.Equal(_now.AddDays(-1), npm.CheckedUtc);   // the result is from the day before
        Assert.Equal("0.47.0", Assert.Single(npm.Items).Latest);
        Assert.Equal(_now, after.CheckedUtc);   // the run happened: it is not tried again until tomorrow
    }

    [Fact]
    public async Task A_host_that_is_no_longer_allowed_drops_its_result()
    {
        var npm = new Fake("npm", "registry.npmjs.org", () => [Item("codex", "0.46.0", "0.47.0")]);
        var first = await UpdateChecker.RunAsync([npm], Hosts("registry.npmjs.org"), _context, UpdateReport.Empty, _now.AddDays(-1), ReportFile, TestContext.Current.CancellationToken);

        var second = await UpdateChecker.RunAsync([npm], Hosts(), _context, first, _now, ReportFile, TestContext.Current.CancellationToken);

        Assert.Empty(second.Sources);
        Assert.Equal(1, npm.Calls);
    }

    [Fact]
    public async Task The_report_is_saved_read_back_and_found_by_kind_app_and_id()
    {
        var run = await UpdateChecker.RunAsync([new Fake("npm", "registry.npmjs.org", () => [Item("codex", "0.46.0", "0.47.0")])], Hosts("registry.npmjs.org"), _context, UpdateReport.Empty, _now, ReportFile, TestContext.Current.CancellationToken);

        var back = UpdateChecker.Load(ReportFile);

        Assert.Equal(run.CheckedUtc, back.CheckedUtc);
        Assert.Equal(UpdateStatus.Available, back.Find("App", "app", "codex")!.Status);
        Assert.Null(back.Find("Plugin", "app", "codex"));
    }

    [Fact]
    public void A_missing_or_broken_report_is_empty_and_a_check_is_due_after_a_day()
    {
        Assert.Null(UpdateChecker.Load(ReportFile).CheckedUtc);
        Directory.CreateDirectory(Path.GetDirectoryName(ReportFile)!);
        File.WriteAllText(ReportFile, "{ not json");
        Assert.Empty(UpdateChecker.Load(ReportFile).Sources);

        Assert.True(UpdateChecker.Due(UpdateReport.Empty, _now));
        Assert.False(UpdateChecker.Due(new(_now.AddHours(-3), []), _now));
        Assert.True(UpdateChecker.Due(new(_now.AddHours(-25), []), _now));
    }
}
