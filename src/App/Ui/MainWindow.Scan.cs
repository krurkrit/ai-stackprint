// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Threading;

namespace AiStackprint.Ui;

internal partial class MainWindow
{
    private static readonly TimeSpan _settle = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Asked: F5, the Rescan button, a changed setting, app or project, or a start with no saved scan: the page is built again. Check: the start's scan
    /// that checks the saved one shown. Watch: files changed (<see cref="ScanWatcher"/>). Check and Watch build the page again only when the result differs.
    /// </summary>
    private enum ScanKind { Asked, Check, Watch }

    private bool _started;   // the first scan of this run is done

    private void Scan() => Fire.Forget(ScanAsync(ScanKind.Asked));

    /// <summary>
    /// The start: the last run's scan at once when it was saved for the same data files (<see cref="ScanSnapshot"/>, read while Avalonia started), then, once
    /// the dashboard has shown, the scan that checks it. The window first shows its loading cards (drawing the whole dashboard takes about 0.3 s: the window
    /// would open that much later). Without a saved scan the loading dashboard shows until the scan is done, as before.
    /// </summary>
    private async Task StartAsync()
    {
        var projects = _s.Projects.Where(Directory.Exists).ToList();
        var checkUpdates = _s.Settings.CheckItemUpdates;
        var updates = Task.Run(() => checkUpdates ? UpdateChecker.Load() : UpdateReport.Empty);   // the Dashboard's Updates card shows the last check from its first draw
        var (last, lastProjects) = await Task.Run(() => (ScanSnapshot.Load(), ProjectHealthCache.Load(projects)));
        _s.Updates = await updates;
        if (last == null)
        {
            await ScanAsync(ScanKind.Asked);
            return;
        }

        Use(last);
        _s.ProjectHealth = lastProjects;
        _s.Checking = true;   // the Changes card waits for the check
        _status = null;
        _scanned = true;
        Refresh();
        await Dispatcher.UIThread.InvokeAsync(() => _perfShown = System.Diagnostics.Stopwatch.GetTimestamp(), DispatcherPriority.Background);   // after the dashboard is drawn
        if (!PerfRun)
        {
            await Task.Delay(_settle);   // the dashboard's first animation runs on a quiet CPU
        }

        RequestLimits();
        await ScanAsync(ScanKind.Check);
    }

    private void Use(ScanSnapshot r)
    {
        _s.Items = r.Items;
        _s.Apps = r.Apps;
        _s.Health = r.Issues;
        _s.Mcp = r.Mcp;
        _s.Hooks = r.Hooks;
        _s.Permissions = r.Permissions;
    }

    private async Task ScanAsync(ScanKind kind)
    {
        if (_scanning)
        {
            ScanPending.Waiting |= kind == ScanKind.Watch;   // files changed during this scan: once more after it
            return;
        }

        _scanning = true;
        UpdateRescan();
        ProjectFiles.Forget();   // a scan lists each project folder anew
        var apps = SettingsStore.Visible(_s.Defs, _s.Settings);
        var defs = LimitAccounts.With(apps, _s.Settings);
        var projects = _s.Projects.Where(Directory.Exists).ToList();   // a missing folder is greyed in the menu until relocated or removed
        var status = _status;   // set while the first scan's loading dashboard is shown
        void Say(string text) { if (status != null) { Dispatcher.UIThread.Post(() => status(text)); } }
        var steps = new List<(string, long)>();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        void Step(string name)
        {
            steps.Add((name, watch.ElapsedMilliseconds));
            watch.Restart();
        }   // each step's time, for the --perf run
        var claudeModel = defs.FirstOrDefault(d => d.Id == "claude-code") is { } cd ? Task.Run(() => UsageStats.LastModel(LogReader.Find(cd, projects, usage: true))) : Task.FromResult<string?>(null);   // its window sets the skill-list budget; finding the logs runs beside the scan
        var (r, lastProjects) = await Task.Run(() =>
        {
            ScanCache.Load();
            var last = ProjectHealthCache.Load(projects);
            Step("cache load");
            var c = Scanner.Collect(defs, projects);
            Step("collect");
            return (c, last);
        });   // the safety, skill and change results of the last run: only changed files are read again
        var (settings, declined) = (_s.Settings, _s.State.AccountsDeclined.ToList());
        var found = await Task.Run(() => LimitAccounts.Found(apps, settings, declined));
        var items = r.Items;
        var keepFound = r.Apps.Any(a => a.Id == CleanupPeriod.App && a.Installed);   // the Health row about how long Claude Code keeps its files
        var archive = _s.Settings.UsageArchiveEnabled ? UsageArchive.Days(_s.Settings.UsageArchiveDays) : 0;
        var (changes, scan, differs, targets) = await Task.Run(async () =>
        {
            Say(DashboardView.Comparing);
            watch.Restart();   // not the wait for the UI thread between the two
            var mcp = McpServers.Read(items).Concat(McpServers.FromPlugins(items)).ToList();
            Step("mcp");
            var hooks = Hooks.Read(items, PathUtil.Home).Concat(Hooks.FromPlugins(items, PathUtil.Home)).ToList();
            Step("hooks");
            var permissions = Permissions.Read(items, hooks);
            Step("permissions");
            // The four checks read the scan's items and do not depend on each other, so they run side by side (the scan cache is thread-safe);
            // each step's time is its own, so together they add up to more than the wall time
            var timed = new List<(string, long)>();
            Task<T> Run<T>(string name, Func<T> check) => Task.Run(() =>
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var v = check();
                lock (timed) { timed.Add((name, sw.ElapsedMilliseconds)); }
                return v;
            });
            var changes = Run("changes", () => ScanDiff.Update(items, ScanDiff.File, mcp, hooks));
            var health = Run("health", () => Health.Compute(items, claudeModel.GetAwaiter().GetResult()));
            var safety = Run("safety", () => SafetyScan.Check(items, PathUtil.Home, (done, total) => { if (done == 1 || done == total || done % 10 == 0) { Say(DashboardView.Safety(done, total)); } }));
            var checks = Run("configs", () => ConfigChecks.ForHealth(items, PathUtil.Home).Concat(ModelRetirement.ForHealth(items, DateOnly.FromDateTime(DateTime.Today)))
                .Concat(CleanupPeriod.ForHealth(defs, items, PathUtil.Home, keepFound, archive) is { } keep ? [keep] : []).ToList());
            await Task.WhenAll(changes, health, safety, checks).ConfigureAwait(false);
            steps.AddRange(timed);
            watch.Restart();
            var today = DateOnly.FromDateTime(DateTime.Today);
            WeekRecord.NoteChanges(WeekRecord.File, changes.Result.Changes, projects, today);
            WeekRecord.NoteWarnings(WeekRecord.File, WeekRecord.Scan, health.Result.Concat(safety.Result).Concat(checks.Result), today);
            var scan = new ScanSnapshot(items, r.Apps, [.. health.Result.Concat(safety.Result).Concat(checks.Result)], mcp, hooks, permissions);
            ScanCache.Save();
            var differs = ScanSnapshot.Save(scan);   // the next start shows it at once
            Step("cache save");
            return (changes.Result, scan, differs, ScanWatcher.For(defs, projects));
        });
        _s.FoundAccounts = found;
        _status = null;
        var first = !_started;
        if (first)
        {
            _perfScanMs = (long)System.Diagnostics.Stopwatch.GetElapsedTime(_perfOpened).TotalMilliseconds;
            _perfSteps = steps;
        }

        _scanning = false;
        _started = true;
        _s.Checking = false;
        _s.Changes = first ? changes : ScanDiff.Then(_s.Changes, changes);   // since the run's first scan compared with the run before
        var rebuild = kind == ScanKind.Asked || differs || (first && found.Count > 0);   // the saved scan shown at the start does not know the folders to offer
        if (rebuild)
        {
            Use(scan);
            if (kind == ScanKind.Asked)
            {
                _s.ProjectHealth = lastProjects;   // the projects' checks of the last run until they are checked again; null (no count yet) when a project is new
            }

            _scanned = true;
            Refresh();
        }
        else if (_body.Content is Avalonia.Controls.Control page)
        {
            DashboardView.ShowChanges(page, _x);   // the same scan: only the Changes card is new (and only on the dashboard)
        }

        UpdateRescan();
        Watch(targets, projects);
        if (kind == ScanKind.Asked && !first)
        {
            Toast.Show(T.Get("scan.done", ("apps", T.Get("common.apps", ("count", _s.Apps.Count(a => a.Installed)))),
                ("skills", T.Get("common.skills", ("count", _s.Items.Count(i => i.Kind == "Skill")))), ("plugins", T.Get("common.plugins", ("count", _s.Items.Count(i => i.Kind == "Plugin"))))), "scan_text");
        }

        if (first && kind == ScanKind.Asked && !PerfRun)
        {
            await Task.Delay(_settle);   // the dashboard's first animation (the "Apps" chart sweeps in) runs on a quiet CPU: the project checks start after it
        }

        if (kind == ScanKind.Asked)
        {
            RequestLimits();
        }

        if (first || rebuild)
        {
            LoadProjectHealth(apps, projects);
        }

        Scanned();
        if (first)
        {
            Started();
        }
    }

    /// <summary>What follows the run's first scan: the --perf run, or the update check, problems found at start and the crash notice.</summary>
    private void Started()
    {
        if (PerfRun)
        {
            RunPerf();   // no update check or crash notice in a measuring run
            return;
        }

        UpdateView.Startup(_x);
        Fire.Forget(LanguageSection.StartupAsync(_x));
        foreach (var problem in new[] { DataFolder.MoveProblem, SettingsStore.Problem, ProjectStore.Problem, AppCatalog.Problem, ModelCatalog.Problem })
        {
            if (problem != null)
            {
                Toast.Show(T.Get(problem), "warning", 10);
            }
        }

        if (CrashLog.TakeNew())
        {
            CrashNotice.Show(_x);
        }
    }
}
