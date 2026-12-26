// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using Avalonia;
using Avalonia.Controls;

namespace AiStackprint.Ui;

internal partial class MainWindow
{
    private Button Go(string icon, string text, string view)
    {
        var page = ItemBrowser.Split(_view).Page;
        return NavBtn(icon, text, () => Go(view), page == view || page.StartsWith(view == "Apps" ? "App:" : view + ":"));
    }

    /// <summary>Views: Dashboard, Apps, App:&lt;id&gt;, Usage:&lt;id&gt; (the same app page, opened from Usage), Plugin, Skill, Command, Agent, Mcp, Usage, Models, Models:&lt;name&gt;, Logs, Logs:&lt;id&gt;, Projects, Project:&lt;path&gt;, an item's page (<see cref="ItemBrowser.View"/>), Health, Settings (opens Settings:&lt;page&gt;), About. Kept in the back/forward history.</summary>
    private void Go(string view)
    {
        if (LeavesEdits(view == "Settings" ? "Settings:" + _lastSetting : view))
        {
            Fire.Forget(AskThenAsync(() => GoNow(view)));
            return;
        }

        GoNow(view);
    }

    /// <summary>Going to <paramref name="target"/> would drop text typed on the Agents sync page.</summary>
    private bool LeavesEdits(string target) => target != _view && _view.StartsWith("Setup:") && _setupDiff.HasEdits;

    private async Task AskThenAsync(Action go)
    {
        if (await _setupDiff.AskLeaveAsync())
        {
            go();
        }
    }

    private void GoNow(string view)
    {
        if (view == "Settings")
        {
            view = "Settings:" + _lastSetting;   // the menu's Settings button opens the subpage seen last
        }

        if (view != _view)
        {
            _restoreScroll = ItemBrowser.Split(_view) is { Item: not null } open && open.Page == view;   // from an item back to its list: where it was
            _back.Push(_view);
            _forward.Clear();
        }
        Show(view);
    }

    private void Show(string view)
    {
        var rescan = InSettings(_view) && !InSettings(view) && _x.SettingsChanged;
        if (InSettings(view))
        {
            if (!InSettings(_view))
            {
                _beforeSettings = _view;   // where Back to app returns to
            }

            if (view.StartsWith("Settings:"))
            {
                _lastSetting = view[9..];
            }
        }

        _view = view;
        if (rescan)
        {
            _x.SettingsChanged = false;
            Scan();
        }
        else
        {
            Refresh();
        }
    }

    /// <summary>Skills or Plugins page filtered to an app and/or a search text.</summary>
    private void Browse(string kind, string? app, string? query)
    {
        Library(kind).Filter(app, query);
        Go(kind);
    }

    /// <summary>A kind's page showing only the items at one level.</summary>
    private void BrowseLevel(string kind, string level)
    {
        Library(kind).Filter(null, null, level);
        Go(kind);
    }

    /// <summary>The Apps, Plugins or Skills page showing only what has a newer version (the Dashboard's Updates card).</summary>
    private void BrowseUpdates(string kind)
    {
        if (kind == "App")
        {
            _apps.OnlyUpdates();
            Go("Apps");
            return;
        }

        Library(kind).OnlyUpdates();
        Go(kind);
    }

    /// <summary>Opens Settings › History showing only one kind of change (a <c>ChangeKind</c>).</summary>
    private void BrowseHistory(string kind)
    {
        _history.Only(kind);
        Go(HistoryPage);
    }

    /// <summary>The Dashboard's Updates card drawn again, alone (an update check started or ended); false when the Dashboard does not show.</summary>
    private bool RedrawUpdates() => _view == "Dashboard" && _body.Content is Control page && DashboardView.ShowUpdates(page, _x);

    private void OpenSession(string appId, string path)
    {
        _logs.Select(appId, path);
        Go("Logs:" + appId);
    }

    private LibraryView Library(string kind) => kind switch { "Plugin" => _plugins, "Command" => _commands, "Agent" => _agents, _ => _skills };

    /// <summary>Opens the page of a skill, plugin, command or agent; anything else opens its app.</summary>
    private void OpenItem(Item i) => Go(i.Kind is "Plugin" or "Skill" or "Command" or "Agent" ? ItemBrowser.View(i.Kind, i) : "App:" + i.App);

    private void RefreshNav()
    {
        if (InSettings(_view))
        {
            RefreshSettingsNav();
            return;
        }

        var nav = new StackPanel { Spacing = Space.XS };   // Fluent: 2 px above and below each entry
        nav.Children.Add(Go("board", T.Get("dashboard.title"), "Dashboard"));
        nav.Children.Add(Go("apps", T.Get("apps.title"), "Apps"));
        nav.Children.Add(Go("puzzle_piece", T.Get("kind.plugins"), "Plugin"));
        nav.Children.Add(Go("sparkle", T.Get("kind.skills"), "Skill"));
        nav.Children.Add(Go("prompt", T.Get("kind.commands"), "Command"));
        nav.Children.Add(Go("bot", T.Get("kind.agents"), "Agent"));
        nav.Children.Add(Go("server", T.Get("servers.title"), "Mcp"));
        nav.Children.Add(Go("flash", T.Get("hooks.title"), "Hooks"));
        nav.Children.Add(Go("agents_sync", T.Get("sync.title"), "Setup"));
        nav.Children.Add(Go("shield", T.Get("permissions.title"), "Permissions"));
        nav.Children.Add(Go("data_pie", T.Get("usage.title"), "Usage"));
        nav.Children.Add(Go("brain_circuit", T.Get("models.title"), "Models"));
        nav.Children.Add(Go("document_text", T.Get("logs.title"), "Logs"));
        nav.Children.Add(Go("stethoscope", T.Get("health.title"), "Health"));
        nav.Children.Add(ProjectsTitle());
        foreach (var p in Ctx.ByName(_s.Projects))
        {
            nav.Children.Add(ProjectRow(p));
        }

        nav.Children.Add(NavBtn("folder_add", T.Get("projects.add"), AddProject));

        var foot = new StackPanel
        {
            Spacing = Space.M,
            Margin = new Thickness(0, Space.L, Space.L, 0)   // the menu has no right padding of its own
        };
        foot.Children.Add(Go("settings", T.Get("settings.title"), "Settings"));
        UpdateRescan();   // the title bar's button

        var dock = new DockPanel();
        DockPanel.SetDock(foot, Dock.Bottom);
        dock.Children.Add(foot);
        dock.Children.Add(NavScroll(nav));
        _side.Child = dock;
    }
}
