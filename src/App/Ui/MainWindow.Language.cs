// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>The views, and how the window changes to another language: views and title bar are made again, since the controls they keep have the texts of the last one.</summary>
internal partial class MainWindow
{
    private LibraryView _skills = null!, _plugins = null!, _commands = null!, _agents = null!;
    private AppsView _apps = null!;
    private HealthView _health = null!;
    private HistoryView _history = null!;
    private McpView _mcp = null!;
    private SetupSyncView _setup = null!;
    private SetupDiffView _setupDiff = null!;
    private HooksView _hooks = null!;
    private PermissionsView _permissions = null!;
    private UsageView _usage = null!;
    private ProjectsView _projects = null!;
    private ModelsView _models = null!;
    private AppDetailView _detail = null!;
    private ProjectView _project = null!;
    private LogsView _logs = null!;
    private CommandPalette _palette = null!;

    private void MakeViews()
    {
        _skills = new LibraryView(_x, "Skill");
        _plugins = new LibraryView(_x, "Plugin");
        _commands = new LibraryView(_x, "Command");
        _agents = new LibraryView(_x, "Agent");
        _apps = new AppsView(_x);
        _detail = new AppDetailView(_x);
        _project = new ProjectView(_x, RemoveProject, RelocateProject);
        _logs = new LogsView(_x);
        _health = new HealthView(_x);
        _history = new HistoryView(_x);
        _mcp = new McpView(_x);
        _setup = new SetupSyncView(_x);
        _setupDiff = new SetupDiffView(_x);
        _hooks = new HooksView(_x);
        _permissions = new PermissionsView(_x);
        _usage = new UsageView(_x);
        _projects = new ProjectsView(_x);
        _models = new ModelsView(_x);
        _palette = new CommandPalette(_x, _overlay, Go);
    }

    /// <summary>A language download or check started or ended: the page that lists them, else the marks: the dot in the Settings menu and the line on the Dashboard.</summary>
    private void LanguagesChanged()
    {
        if (_view == LanguageSection.Page || (_view == "Dashboard" && !RedrawUpdates() && _s.Languages.Updates.Count > 0))
        {
            Refresh();   // the Dashboard: it has no Updates card yet
        }
        else if (_scanned && InSettings(_view))
        {
            RefreshNav();
        }
    }

    /// <summary>
    /// Shows the language the settings name: page, side menu, title bar, search, tray and widget. While its texts are typed (<paramref name="typing"/>) the page
    /// with the text boxes stays, so the cursor does; everything around it changes.
    /// </summary>
    private void Relanguage(bool typing)
    {
        T.Choose(_s.Settings);
        Ui.Theme.Appearance(Application.Current!, _s.Settings);   // the font follows the language
        if (!typing)
        {
            Leave(_shownView);
            _logs.Release();
            if (_body.Content is ScrollViewer page)
            {
                _scrollAt[_view] = page.Offset;   // the same page, built again, stays where it was
                _restoreScroll = true;
            }

            _shownView = "";
        }

        _palette.Close();
        MakeViews();
        _root.Children.RemoveAt(0);
        var bar = TitleBar();
        Grid.SetColumnSpan(bar, 2);
        _root.Children.Insert(0, bar);
        if (typing)
        {
            RefreshNav();
        }
        else
        {
            Refresh();
        }

        _host?.Relanguage(typing);
    }
}
