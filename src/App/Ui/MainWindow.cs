// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal partial class MainWindow : Window
{
    private const double StartWidth = 1280, StartHeight = 820, MinimumWidth = 900;
    private const double OpenWidth = 240, ClosedWidth = 64;
    private readonly AppState _s;
    private readonly AppHost? _host;
    private readonly Border _side;
    private readonly ContentControl _body = new();
    private readonly Ctx _x;
    private readonly SettingsView _settings;
    private readonly Grid _root;
    private string _view = "Dashboard";
    private bool _navOpen = true, _wasLogs, _scanning, _scanned;
    private readonly Border _frame = null!;

    /// <summary>A window with its own settings and limits (tests).</summary>
    public MainWindow() : this(null) { }

    /// <summary>The app's window: settings, projects and live limits are the <paramref name="host"/>'s, so they outlive the window while the app runs in the tray.</summary>
    internal MainWindow(AppHost? host)
    {
        _host = host;
        _s = host?.S ?? new AppState();
        Title = "AI Stackprint";
        Width = StartWidth;
        Height = StartHeight;
        MinWidth = MinimumWidth;
        using (var icon = typeof(MainWindow).Assembly.GetManifestResourceStream("app-icon.ico"))
        {
            if (icon != null)
            {
                Icon = new WindowIcon(icon);
            }
        }

        if (host == null)
        {
            _s.Settings = SettingsStore.Load();   // first: it hands values older versions kept there to state.json
            _s.State = StateStore.Load();
            _s.Tags = TagStore.Load();
            LoadProjects();
            T.Choose(_s.Settings);   // before the font: it follows the language
        }

        KeepPlace();
        Table.VirtualFrom = _s.Settings.VirtualListRows;
        Ui.Theme.Appearance(Application.Current!, _s.Settings);
        _x = new Ctx(_s, this, Go, Scan)
        {
            AddApp = AddApp,
            AddProject = AddProject,
            FindProjects = FindProjects,
            ChooseProjectApps = ChooseProjectApps,
            Restyle = Restyle,
            Relanguage = Relanguage,
            Reload = Reload,
            Refresh = Refresh,
            Open = OpenItem,
            Browse = Browse,
            BrowseLevel = BrowseLevel,
            BrowseUpdates = BrowseUpdates,
            BrowseHistory = BrowseHistory,
            ShowKeys = () =>
            {
                _permissions.ShowKeys();
                Go("Permissions");
            },
            ShowProviders = () =>
            {
                _s.State.ModelsTab = "Providers";   // the Models page opens on the tab state.json names
                Go("Models");
            },
            RedrawUpdates = RedrawUpdates,
            LanguagesChanged = LanguagesChanged,
            OpenSession = OpenSession,
            Limits = host?.Limits ?? new LimitsService(() => _s.Settings),
            Archive = host?.Archive ?? UsageArchive.Default(() => _s.Settings),
            Host = host
        };
        _settings = new SettingsView(_x);
        MakeViews();
        _side = new Border
        {
            Width = OpenWidth,
            ClipToBounds = true,
            Padding = new Thickness(Space.L, Space.L, 0, Space.L),   // no right padding: the menu's list keeps it inside, where its scroll bar lies (MainWindow.Menu)
            BorderThickness = new Thickness(0, 0, Stroke.Thin, 0),   // a line between the side menu and the page
            Transitions = [new DoubleTransition
            {
                Property = WidthProperty,
                Duration = TimeSpan.FromMilliseconds(160),
                Easing = new CubicEaseOut()
            }]
        }.Themed(Border.BackgroundProperty, SideKey).Themed(Border.BorderBrushProperty, BorderKey);
        var main = new DockPanel();
        main.Children.Add(_body);
        _root = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            RowDefinitions = new RowDefinitions("Auto,*")
        }.Themed(Panel.BackgroundProperty, MainKey);
        var bar = TitleBar();
        Grid.SetColumnSpan(bar, 2);
        Grid.SetRow(_side, 1);
        Grid.SetRow(main, 1);
        GoAction = Go;
        Grid.SetColumn(main, 1);
        _root.Children.Add(bar);
        _root.Children.Add(_side);
        _root.Children.Add(main);
        Toast.Host = new StackPanel
        {
            Spacing = Space.M,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, Space.XXXL, Space.XXL)
        };
        Grid.SetColumnSpan(Toast.Host, 2);
        Grid.SetColumnSpan(_overlay, 2);
        Grid.SetRowSpan(Toast.Host, 2);
        Grid.SetRowSpan(_overlay, 2);
        _root.Children.Add(Toast.Host);
        _root.Children.Add(_overlay);
        _frame = new Border
        {
            BorderThickness = new Thickness(Stroke.Thin),
            Child = _root
        }.Themed(Border.BorderBrushProperty, BorderKey);   // a square 1 px line around the whole window
        Content = _frame;
        PropertyChanged += (_, e) =>
        {
            if (e.Property == WindowStateProperty || e.Property == OffScreenMarginProperty)
            {
                FitFrame();
            }

            if (e.Property == WindowStateProperty)
            {
                UpdateMaxButton();
                ShownAgain();   // restored from the taskbar: files that changed meanwhile are scanned now
            }
        };
        FitFrame();
        _body.Content = DashboardView.Loading(out var status);
        _status = status;   // the first scan: the dashboard's controls, each card with the loading icon

        Keys();
        Limits();
        // Right-click on any text copies it (the selection, or the whole block): also for text in buttons and clickable rows, where a drag cannot select (one shared menu, no per-block cost)
        AddHandler(PointerReleasedEvent, CopyMenu, Avalonia.Interactivity.RoutingStrategies.Tunnel, handledEventsToo: true);
        ActualThemeVariantChanged += (_, _) => RefreshNav();   // OS theme change or sun/moon click
        Tray();
        Opened += (_, _) =>
        {
            if (_perfOpened != 0)
            {
                ShownAgain();   // from the tray: the scan already ran
                return;
            }

            _perfOpened = System.Diagnostics.Stopwatch.GetTimestamp();
            if (_host == null)
            {
                _s.Use(AppCatalog.Read());   // the app's host read it already
            }

            Fire.Forget(StartAsync());
        };
        Closed += (_, _) => StopWatching();
    }

    /// <summary>The line stays inside the screen when the window is maximized (Windows draws a maximized window a few pixels beyond the screen edge).</summary>
    private void FitFrame() => _frame.Margin = WindowState == WindowState.Maximized ? OffScreenMargin : new Thickness(0);

    private void CopyMenu(object? sender, Avalonia.Input.PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton != Avalonia.Input.MouseButton.Right || e.Source is not TextBlock { Text.Length: > 0 } tb)
        {
            return;
        }

        // Selected text copies just the selection; otherwise the block's whole text
        var chosen = tb is SelectableTextBlock { SelectedText.Length: > 0 } sel ? sel.SelectedText : tb.Text;
        var item = new MenuItem { Header = tb is SelectableTextBlock { SelectedText.Length: > 0 } ? T.Get("common.copySelection") : T.Get("common.copy") };
        item.Click += (_, _) => Toast.Copy(this, chosen, T.Get("toast.textCopied"));
        new ContextMenu { Items = { item } }.Open(tb);
        e.Handled = true;
    }
}
