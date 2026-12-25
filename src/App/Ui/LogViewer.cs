// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Read-only viewer for one log file: Raw (highlighted text) or Conversation (sessions), search with a results list and jump-to-line.</summary>
internal partial class LogViewer
{
    private readonly Ctx _x;
    private readonly TextBox _query = SearchBox("Search this file").With(t => t.MinWidth = Widths.Field);
    private readonly DispatcherTimer _wait = new() { Interval = TimeSpan.FromMilliseconds(250) };   // search after a short pause in typing: a raw search reads the whole file
    private readonly ToggleButton _case = new()
    {
        Content = "Aa",
        Padding = new Thickness(Space.M, Space.XS)
    }, _regex = new()
    {
        Content = ".*",
        Padding = new Thickness(Space.M, Space.XS)
    }, _only = new()
    {
        Content = "Only matching",
        Padding = new Thickness(Space.M, Space.XS)
    };
    private readonly ContentControl _view = new(), _results = new();
    private readonly TextBlock _status = Txt("", TextSize.Description, false, Muted);
    private readonly TextBlock _changed = Txt("", TextSize.Description, false, Muted);   // Lines changed: the session's added and removed lines
    private readonly Button _newer;        // "New lines": the file grew while Follow is off
    private readonly Border _jumping = new Border   // over the log while a search result is being shown: the loading icon, at once
    {
        IsVisible = false,
        Child = Busy.Loading("Going to the result…").With(c =>
        {
            c.HorizontalAlignment = HorizontalAlignment.Center;
            c.VerticalAlignment = VerticalAlignment.Center;
        })
    }.Themed(Border.BackgroundProperty, Background);
    private LogFile? _file;
    private CodeView? _code;
    private ReadableLog? _readable;
    private string _raw = "";
    private long _firstLine = 1;           // file line number of the first line in the raw view
    private long _readSize;                // file size when it was last read: what grew after it is highlighted
    private bool _window;                  // raw view shows a window around a search hit instead of the tail
    private CancellationTokenSource? _search;
    public bool Readable { get; set; } = true;

    /// <summary>With Readable on: one line per step (a click opens its card) instead of cards.</summary>
    public bool Compact { get; set; }
    public bool Follow { get; set; }

    public LogViewer(Ctx ctx)
    {
        _x = ctx;
        ToolTip.SetTip(_case, "Match case");
        ToolTip.SetTip(_regex, "Regular expression");
        ToolTip.SetTip(_only, "Show only matching lines (Raw)");
        ToolTip.SetTip(_all, "On: search all this app's logs. Off: this file only.");
        foreach (var t in new[] { _case, _regex, _only, _all })
        {
            t.VerticalContentAlignment = VerticalAlignment.Center;
        }

        ToolTip.SetTip(_query, "Words in any order; \"quotes\" for phrases.\nFilters: role:user, role:assistant, tool:bash, role:error, role:warn.\nEnter: next. Shift+Enter: previous.");
        _wait.Tick += (_, _) =>
        {
            _wait.Stop();
            Search();
        };
        _query.TextChanged += (_, _) =>
        {
            _wait.Stop();
            _wait.Start();
        };
        _all.IsCheckedChanged += (_, _) => Search();
        _case.IsCheckedChanged += (_, _) => Search();
        _regex.IsCheckedChanged += (_, _) => Search();
        _only.IsCheckedChanged += (_, _) => Render(false);
        _query.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter)
            {
                Next(e.KeyModifiers.HasFlag(Avalonia.Input.KeyModifiers.Shift) ? -1 : 1);
                e.Handled = true;
            }
        };
        _newer = Btn("New lines", () =>
        {
            if (_window || _agentsWindow)
            {
                ShowLatest();
            }
            else
            {
                ShowNew();
            }
        }, true, "chevron_down")
            .With(b =>
            {
                b.IsVisible = false;
                b.HorizontalAlignment = HorizontalAlignment.Right;
                b.VerticalAlignment = VerticalAlignment.Bottom;
                b.Margin = new Thickness(0, 0, Space.XXL, Space.XL);
                ToolTip.SetTip(b, "The file grew: show the newest lines");
            });
    }

    private bool CanRead => _file != null && (LogParsers.Find(_file.Format) != null || LineLogs.Is(_file.Format));
    private bool IsLines => LineLogs.Is(_file?.Format);
    private bool ShowReadable => Readable && CanRead;

    /// <summary>The app's name for the session (the file name is then in its tip), else the file name.</summary>
    private static TextBlock Heading(LogFile f)
    {
        var file = Path.GetFileName(f.Path);
        var title = Title(new SessionNames().Of(f.Path) ?? file, TextSize.Subtitle);
        ToolTip.SetTip(title, file);
        return title;
    }

    public Control Build(LogFile? f, Action rebuild)
    {
        if (f?.Path != _file?.Path)
        {
            _code?.Dispose();
            _code = null;
            _window = false;
            _agentsFrom = null;
            _aroundLine = 0;
            _aroundAgent = null;
            _agentsWindow = false;
            _hits.Clear();
        }
        _file = f;
        ShowLinesChanged(f);
        if (f == null)
        {
            return Card(Txt("Select a log file.", TextSize.Body, false, Muted));
        }

        var mode = CanRead ? ModeSwitch(rebuild) : null;
        // One row: search and what it searches at the left; the view (icons), then the file buttons, at the right. Follow is a switch on the Files card.
        // F5 reloads (no Reload button: the folder is watched).
        static WrapPanel Bar(params Control?[] controls)
        {
            var bar = new WrapPanel();
            foreach (var c in controls.OfType<Control>())
            {
                bar.Children.Add(c.With(k =>
                {
                    k.Margin = new Thickness(0, 0, Space.S, Space.S);
                    k.Height = Theme.InputHeight;
                }));   // one height for every control in the row
            }

            return bar;
        }

        var tools = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = Space.L };
        tools.Children.Add(Bar(_query.Free(), _case.Free(), _regex.Free(), Several ? _all.Free() : null, ShowReadable ? null : _only.Free()));
        tools.Children.Add(Bar(mode, ExportButton(), BookmarksButton(),
            IconBtn("open", "Open file", () => PathUtil.OpenFile(f.Path)), IconBtn("folder_open", "Open folder", () => PathUtil.OpenFolder(f.Path))).With(b => Grid.SetColumn(b, 1)));

        var head = new StackPanel
        {
            Spacing = Space.M,
            Margin = new Thickness(0, 0, 0, Space.S),
            Children = { Row(Heading(f), _changed.Free().With(s => s.VerticalAlignment = VerticalAlignment.Center), _status.Free().With(s => s.VerticalAlignment = VerticalAlignment.Center)), tools }
        };

        var body = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            ColumnSpacing = Space.L,
            Height = Heights.ViewerL
        };
        _newer.IsVisible = false;
        body.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(Radius.M),
            ClipToBounds = true,
            Child = new Panel { Children = { _view.Free(), _newer.Free(), _jumping.Free() } }
        });
        body.Children.Add(_results.Free().With(r => Grid.SetColumn(r, 1)));
        var dock = new DockPanel();
        DockPanel.SetDock(head, Dock.Top);
        dock.Children.Add(head);
        dock.Children.Add(body);
        LoadAsync(true);
        return Card(dock);
    }

    private const int ReadableBytes = 8 << 20, RawBytes = 256 * 1024;

    /// <summary>Highlight time for new content, from Settings (0 = off).</summary>
    private double FadeSeconds => Math.Clamp(_x.S.Settings.FadeSeconds, 1, 60);
}
