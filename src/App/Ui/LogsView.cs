// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Logs page: an App drop-down at the top right; for the selected app a summary, its log files (select, delete to Trash) and the viewer.
/// The selected app's log folders are watched while the page is open: new, removed and renamed files update the list,
/// and a file that grows gets its size and time updated in place.
/// </summary>
internal partial class LogsView(Ctx x)
{
    private string? _app;
    private LogFile? _file;
    private List<LogFile> _files = [];
    private readonly HashSet<string> _checked = [];
    private SessionNames _names = new();   // what each app calls its sessions; made again with each listing
    private LogViewer _viewer = new(x);
    private LogSummaryCard _summary = new();
    private ContentControl _table = new();
    private LogFolderWatcher? _watcher;
    private string? _watching;   // app whose folders are watched
    private string? _want;       // a session another page asked for: opened once the files are listed

    /// <summary>Another page (a chart) opens a session: this app's page, with that file open in the viewer.</summary>
    public void Select(string appId, string path)
    {
        if (appId != _app)
        {
            _app = appId;
            _file = null;
            _checked.Clear();
            _rows = RowsStep;
        }
        else if (_files.FirstOrDefault(f => f.Path == path) is { } known)
        {
            _file = known;
        }

        _want = path;
        _scroll = null;   // the page opens at the top, where the viewer is
    }

    private IEnumerable<AppDefinition> Apps => x.S.Defs.Where(d => d.Logs.Count > 0 && x.ShownApps.Any(a => a.Id == d.Id));

    /// <summary>The viewer asks the page for the file list and to open another file.</summary>
    private void Wire(LogViewer v)
    {
        v.Files = () => _files;
        v.OpenFile = f =>
        {
            if (_app != null && x.S.Def(_app) is { } def)
            {
                Open(def, f, true);
            }
        };
    }

    /// <summary>The Bookmarks button's list (errors, bookmarks and notes), for tests.</summary>
    internal StackPanel MarksList() => _viewer.MarksList(() => { });

    public Control Build(string? appId)
    {
        Wire(_viewer);
        var keep = appId == null || appId == _app ? _scroll?.Offset : null;   // the same app built again (view switch, follow, delete): stay where the user was
        if (appId != null && appId != _app)
        {
            _app = appId;
            _file = null;
            _checked.Clear();
            _rows = RowsStep;
        }
        _app ??= Apps.FirstOrDefault(d => x.Info(d.Id)?.Installed == true)?.Id ?? Apps.FirstOrDefault()?.Id;
        var def = _app == null ? null : x.S.Def(_app);
        var loading = def != null && _filesApp != def.Id;   // when the app changes (or the page is opened) its folders are read in the background
        if (!loading)
        {
            _file ??= _files.FirstOrDefault();   // the files are already read (and kept current by the watcher): a click on a file does not read the folders again
        }

        var pane = new ContentControl { Content = BuildRight(def, loading) };

        var g = new Grid();
        var scroll = _scroll = new ScrollViewer { Content = pane };
        if (keep is { } at && !loading)
        {
            Dispatcher.UIThread.Post(() => scroll.Offset = at, DispatcherPriority.Loaded);   // after the first layout, when the height is known
        }

        g.Children.Add(scroll);
        if (loading)
        {
            LoadFiles(def!, pane);
        }

        g.AttachedToVisualTree += (_, _) => Watch(def);
        g.DetachedFromVisualTree += (_, _) => Watch(null);
        return g;
    }

    /// <summary>The right side: title, summary, files and viewer. While the files are still being read the cards are there and show the loading icon.</summary>
    private StackPanel BuildRight(AppDefinition? def, bool loading)
    {
        var head = new StackPanel
        {
            Spacing = Space.S,
            Children = { def == null ? H1("Logs") : H1("Logs", "Logs", def.Name) }
        };
        if (def != null)
        {
            head.Children.Add(Txt("Looks in: " + string.Join("  ·  ", def.Logs.Where(l => PathUtil.OsMatches(l.Os)).Select(l => l.Path)) + "  ·  watching for changes · F5 reads again", TextSize.Description, false, Muted));
        }

        var right = new StackPanel
        {
            Spacing = Space.XL,
            Margin = new Thickness(Space.Page, Space.XXXL, Space.Page, Space.XXXL),
            Children = { Header(head) }
        };
        if (def != null)
        {
            right.Children.Add(loading ? Section("data_pie", "Summary", Busy.Loading("Reading log folders…")) : _summary.Build(_files));
            if (Dots(def, loading) is { } dots)
            {
                right.Children.Add(dots);
            }

            // Follow first, then one Delete menu (four buttons did not fit on a line); each choice still asks before anything moves to the Recycle Bin
            var del = DangerBtn("Delete…", () => { }, "delete");
            var menu = new MenuFlyout();
            void Choice(string text, Func<List<LogFile>> files)
            {
                var item = new MenuItem { Header = text };
                item.Click += (_, _) => Delete(files());
                menu.Items.Add(item);
            }

            Choice("Selected files", () => [.. _files.Where(f => _checked.Contains(f.Path))]);
            foreach (var days in new[] { 7, 30, 90 })
            {
                Choice($"Older than {days} days", () => LogTrash.OlderThan(_files, days));
            }

            del.Flyout = menu;
            var follow = _follow = new ToggleSwitch
            {
                OnContent = "Follow newest",
                OffContent = "Follow newest",
                IsChecked = _viewer.Follow
            };
            ToolTip.SetTip(follow, "Follow the newest log. Opening an older file stops it.");
            follow.IsCheckedChanged += (_, _) =>
            {
                if ((follow.IsChecked == true) == _viewer.Follow)
                {
                    return;
                }

                _viewer.Follow = follow.IsChecked == true;
                if (_viewer.Follow)
                {
                    _file = _files.FirstOrDefault();
                }

                x.Go("Logs:" + _app);
            };
            right.Children.Add(Section("document_text", "Files", new StackPanel
            {
                Spacing = Space.L,
                Children = { new ScrollViewer
                {
                    MaxHeight = Heights.List,
                    Content = _table.Free()
                } }
            }, follow, del));
            if (loading)
            {
                _table.Content = Busy.Loading("Reading log folders…");
            }
            else
            {
                FillTable(def);
            }
        }
        _viewerHost = new ContentControl
        {
            Content = loading ? Card(Busy.Loading("Reading log folders…")).With(c => c.MinHeight = Heights.ViewerL)   // as tall as the viewer: nothing moves when it arrives
                : def == null ? Empty("No readable logs yet. Apps that keep logs (Claude Code, Codex, OpenCode and others) show up here once installed.")
                : _files.Count == 0 ? Empty("No log files yet.")
                : _viewer.Build(_file, () => x.Go("Logs:" + _app))
        };
        right.Children.Add(_viewerHost);
        return right;
    }

    /// <summary>Why there is no log to show (instead of "Select a log file." with nothing to select).</summary>
    private static Border Empty(string why) => Card(Txt(why, TextSize.Body, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap));

    /// <summary>The title with the App drop-down at the top right (installed apps first); choosing an app opens its logs.</summary>
    private Grid Header(Control head)
    {
        var apps = Apps.OrderByDescending(d => x.Info(d.Id)?.Installed == true).ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase).ToList();
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        header.Children.Add(head);
        if (apps.Count > 0)
        {
            var current = apps.FirstOrDefault(d => d.Id == _app);
            var combo = new ComboBox
            {
                ItemsSource = apps,
                SelectedItem = current,
                MinWidth = Widths.Field,
                VerticalAlignment = VerticalAlignment.Top,
                ItemTemplate = new FuncDataTemplate<AppDefinition>((d, _) => d == null ? new Panel() : AppName(d.Logo, d.Category, d.Name, Sizes.LogoS))   // null while Avalonia recycles an item container
            };
            Avalonia.Automation.AutomationProperties.SetName(combo, "App");
            combo.SelectionChanged += (_, _) =>
            {
                if (combo.SelectedItem is AppDefinition d && d.Id != _app)
                {
                    // Posted: the page that holds this drop-down is replaced only after the drop-down has closed (replacing it while it closes crashed)
                    Dispatcher.UIThread.Post(() => x.Go("Logs:" + d.Id));
                }
            };
            Grid.SetColumn(combo, 1);
            header.Children.Add(combo);
        }

        return header;
    }

    private ScrollViewer? _scroll;
    private ToggleSwitch? _follow;
    private ContentControl _viewerHost = new();

    private string? _filesApp;   // the app whose files _files holds; the watcher keeps them current while the page is open
}
