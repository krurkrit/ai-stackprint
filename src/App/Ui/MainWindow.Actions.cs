// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;

namespace AiStackprint.Ui;

internal partial class MainWindow
{
    /// <summary>Re-applies Appearance settings and rebuilds the UI so sizes and weights take effect.</summary>
    private void Restyle()
    {
        Ui.Theme.Appearance(Application.Current!, _s.Settings);
        Refresh();
    }

    /// <summary>After an import: settings, projects and apps are read from their files again, then a rescan.</summary>
    private void Reload()
    {
        var language = _s.Settings.Language;
        _s.Settings = SettingsStore.Load();
        Table.VirtualFrom = _s.Settings.VirtualListRows;
        _s.Projects.Clear();
        _s.ProjectAdded.Clear();
        _s.ProjectApps.Clear();
        LoadProjects();
        _s.Tags = TagStore.Load();   // an import or its restore may have changed them
        _s.Use(AppCatalog.Read());
        Ui.Theme.Appearance(Application.Current!, _s.Settings);
        if (_s.Settings.Language != language)
        {
            Relanguage(false);
        }

        Scan();
    }

    private bool _firstShow = true;
    private Action<string>? _status;   // the loading dashboard's "what the scan is doing" text, during the first scan

    private void Refresh()
    {
        if (!_scanned)
        {
            return;   // the first scan shows its own loading line
        }

        RefreshNav();
        UpdateHistoryButtons();
        _x.Escape = null;
        var inLogs = _view == "Logs" || _view.StartsWith("Logs:");
        var leftLogs = _wasLogs && !inLogs;
        _wasLogs = inLogs;
        if (leftLogs)
        {
            _logs.Release();   // the Logs page keeps no file text, controls or watcher once it is closed
        }

        var samePage = _shownView == _view;
        if (!samePage)
        {
            if (_shownView != "" && _body.Content is Avalonia.Controls.ScrollViewer leaving)
            {
                _scrollAt[_shownView] = leaving.Offset;   // Back and Forward open this page where it was left
            }

            Leave(_shownView);
            _shownView = _view;
        }

        var scrolled = samePage && _body.Content is Avalonia.Controls.ScrollViewer old ? old.Offset : (Vector?)null;
        var (shownPage, item) = ItemBrowser.Split(_view);
        _x.Item = item;
        _body.Content = shownPage switch
        {
            "Dashboard" => DashboardView.Build(_x),
            "Apps" => _apps.Build(),
            HistoryPage => _history.Build(),
            _ when InSettings(_view) => _settings.Build(SettingsPage()),
            "Plugin" => _plugins.Build(),
            "Skill" => _skills.Build(),
            "Command" => _commands.Build(),
            "Agent" => _agents.Build(),
            "Health" => _health.Build(),
            "Mcp" => _mcp.Build(),
            "Setup" => _setup.Build(),
            _ when _view.StartsWith("Setup:") => _setupDiff.Build(_view[6..]),
            "Hooks" => _hooks.Build(),
            "Permissions" => _permissions.Build(),
            "Usage" => _usage.Build(),
            _ when _view.StartsWith("Usage:") => _detail.Build(_view[6..], "Usage"),
            "Models" => _models.Build(),
            _ when _view.StartsWith("Models:") => _models.Build(_view[7..]),
            "Logs" => _logs.Build(null),
            _ when _view.StartsWith("Logs:") => _logs.Build(_view[5..]),
            _ when _view.StartsWith("App:") => _detail.Build(_view[4..]),
            "Projects" => _projects.Build(),
            _ when shownPage.StartsWith("Project:") => _project.Build(shownPage[8..]),
            _ => DashboardView.Build(_x)
        };
        if (scrolled is { } offset && _body.Content is Avalonia.Controls.ScrollViewer page)
        {
            KeepScroll(page, offset);
        }
        else if (!samePage && _restoreScroll && _scrollAt.TryGetValue(_view, out var before) && _body.Content is Avalonia.Controls.ScrollViewer back)
        {
            KeepScroll(back, before);
        }

        _restoreScroll = false;

        if (!samePage && !_firstShow && _body.Content is Avalonia.Controls.Control shown)
        {
            Motion.Enter(shown, Duration.Normal);   // another page fades in (no slide: moving a whole page makes its lists work out their rows each frame); the same page rebuilt stays still
        }

        if (_firstShow)
        {
            _firstShow = false;
            if (_body.Content is Avalonia.Controls.Control first)
            {
                Reveal.Fade(first);   // the first scan is done: the data fades in over the loading cards
            }
        }

        MemoryTrim.Request();   // the page that was just replaced
    }

    private string _shownView = "";
    private readonly Dictionary<string, Vector> _scrollAt = [];   // where each page was scrolled when it was left
    private bool _restoreScroll;                                    // set by Back and Forward: the page opens where it was left; a side menu click opens at the top

    /// <summary>
    /// The same page built again (a setting changed, a rescan) opens where it was scrolled, not at the top. The offset is set once the new
    /// page is laid out: before that its height is 0 and the offset would be cut to 0.
    /// </summary>
    private static void KeepScroll(Avalonia.Controls.ScrollViewer page, Vector at)
    {
        void Laid(object? s, EventArgs e)
        {
            page.LayoutUpdated -= Laid;
            page.Offset = at;
        }

        page.LayoutUpdated += Laid;
    }

    /// <summary>
    /// Another page opens: the view that was shown lets go of the controls it keeps, which would otherwise keep its whole page in memory.
    /// A refresh of the same page (a rescan) keeps them, so the search box keeps its focus and text.
    /// </summary>
    private void Leave(string view)
    {
        switch (ItemBrowser.Split(view).Page)
        {
            case var v when v.StartsWith("Settings:Language"):
                _settings.Leave();
                break;
            case "Apps":
                _apps.Leave();
                break;
            case "Plugin":
                _plugins.Leave();
                break;
            case "Skill":
                _skills.Leave();
                break;
            case "Command":
                _commands.Leave();
                break;
            case "Agent":
                _agents.Leave();
                break;
            case "Mcp":
                _mcp.Leave();
                break;
            case var v when v.StartsWith("Setup:"):
                _setupDiff.Leave();
                break;
            case "Setup":
                _setup.Leave();
                break;
            case "Hooks":
                _hooks.Leave();
                break;
            case "Permissions":
                _permissions.Leave();
                break;
            case "Projects":
                _projects.Leave();
                break;
            case "Usage":
                _usage.Leave();
                break;
            case "Health":
                _health.Leave();
                break;
            case HistoryPage:
                _history.Leave();
                break;
            case var v when v.StartsWith("Models"):
                _models.Leave();
                break;
            case var v when v.StartsWith("App:") || v.StartsWith("Usage:"):
                _detail.Leave();
                break;
            case var v when v.StartsWith("Project:"):
                _project.Leave();
                break;
        }
    }

    private void AddApp() => Fire.Forget(AddAppAsync());

    private async Task AddAppAsync()
    {
        var def = await new AddAppDialog().ShowDialog<AppDefinition?>(this);
        if (def == null)
        {
            return;
        }

        if (AppCatalog.SaveUser(def) is { } refused)
        {
            Toast.Show(T.Get(refused), "warning");   // the dialog checks first; this is the same check at save time
            return;
        }

        _s.Use(AppCatalog.Read());
        _view = "App:" + def.Id;
        Scan();
    }

    private int _healthRun;

    /// <summary>
    /// The projects' checks, after the dashboard shows (they walk every project folder, and only the Health tile, the badge and the Health page need them).
    /// Until then the last run's results are shown (<see cref="ProjectHealthCache"/>); these are saved for the next start. A newer scan makes an older run's result stale: it is dropped.
    /// </summary>
    private void LoadProjectHealth(List<AppDefinition> defs, List<string> projects) => Fire.Forget(LoadProjectHealthAsync(defs, projects));

    private async Task LoadProjectHealthAsync(List<AppDefinition> defs, List<string> projects)
    {
        var run = ++_healthRun;
        var uses = new List<ContextUse>();
        var found = await Task.Run(() =>
        {
            var f = ProjectChecks.ForHealth(defs, projects, PathUtil.Home, uses);
            ProjectHealthCache.Save(projects, f);
            WeekRecord.NoteWarnings(WeekRecord.File, WeekRecord.Projects, f, DateOnly.FromDateTime(DateTime.Today));
            return f;
        });
        ProjectsChecked();
        if (run != _healthRun)
        {
            return;
        }

        var same = _s.ProjectHealth is { } shown && System.Text.Json.JsonSerializer.Serialize(shown) == System.Text.Json.JsonSerializer.Serialize(found);   // the last run's, shown at start: usually the same
        _s.ProjectHealth = found;
        _s.ContextUses = [.. uses.Where(u => ProjectApps.For(_s, u.Project).Contains(u.AppId))];   // only the apps each project uses
        var first = !projects.TrueForAll(_s.ContextProjects.Contains);
        _s.ContextProjects.UnionWith(projects);
        _x.Host?.CheckContextAlerts(_s.ContextUses);
        _x.Host?.CheckSpend();
        RefreshNav();
        if ((!same && _view is "Dashboard" or "Health" or "Projects") || (first && _view.StartsWith("Project:", StringComparison.Ordinal)))
        {
            Refresh();
        }
    }
}
