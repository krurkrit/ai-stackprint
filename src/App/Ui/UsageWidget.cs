// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The usage widget: a small borderless window with each limit the user chose (docs/mockups/tray-widget.png). Only the card's background is see-through
/// (<see cref="Models.Settings.WidgetOpacity"/>); under the pointer it turns opaque. Its theme and colors are its own (<see cref="WidgetLook"/>). Dragged anywhere but a button; its place is kept per screen in state.json.
/// </summary>
internal sealed partial class UsageWidget : Window
{
    private readonly AppHost _h;
    private readonly Border _back = new Border { CornerRadius = new CornerRadius(Radius.L) }.Themed(Border.BackgroundProperty, Surface);
    private readonly ContentControl _body = new();
    private readonly DispatcherTimer _save;

    public UsageWidget(AppHost h)
    {
        _h = h;
        Title = T.Get("widget.window");
        WindowDecorations = WindowDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        Width = Widths.Widget;   // a fixed width, so it does not jump when a line changes; the bars take what the labels leave
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = h.S.Settings.WidgetOnTop;
        if (!Motion.Disabled && h.S.Settings.Animations)
        {
            _back.Transitions = [new DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(Duration.Fast) }];
        }

        var card = new Border
        {
            CornerRadius = new CornerRadius(Radius.L),
            BorderThickness = new Thickness(Stroke.Thin),
            Padding = CardPadding,
            Child = new StackPanel { Children = { Header(), _body } }
        }.Themed(Border.BorderBrushProperty, BorderKey);
        Content = new Panel { Children = { _back, card } };
        Move = BeginMoveDrag;
        // On the window, not the card: the card has no fill, so a press between the rows hits the background layer beside it and never reached
        // the card. Buttons and app names handle their own press, so it does not come here.
        PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                Move(e);
                SavePlace();   // on Windows the drag has ended here: kept at once, even if the widget is hidden a moment later
            }
        };
        PointerEntered += (_, _) => _back.Opacity = 1;
        PointerExited += (_, _) => _back.Opacity = BackOpacity(h);
        _save = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (_, _) => SavePlace());
        PositionChanged += (_, _) =>
        {
            if (_placing)
            {
                return;
            }

            _save.Stop();
            _save.Start();
        };
        _clock = new DispatcherTimer(TimeSpan.FromMinutes(1), DispatcherPriority.Background, (_, _) => Update());   // "full about" and the pace marks move with time
        Opened += (_, _) => PutBack();
        SizeChanged += (_, _) => PutBack();   // a row more or less: it grows away from the side it is kept against
        Screens.Changed += ScreensChanged;
        Closing += (_, _) =>
        {
            if (_save.IsEnabled)
            {
                SavePlace();   // moved less than a second ago (a drag that returned at once, on Linux and macOS)
            }
        };
        Closed += (_, _) =>
        {
            Screens.Changed -= ScreensChanged;
            _save.Stop();
            _clock.Stop();
        };
        ActualThemeVariantChanged += (_, _) => Update();
        _clock.Start();
        Update();
    }

    private readonly DispatcherTimer _clock;

    /// <summary>The card's padding, also used by its settings and the tray's (<see cref="WidgetCard"/>).</summary>
    internal static readonly Thickness CardPadding = new(Space.L, Space.M + Space.XXS, Space.L, Space.L);

    private void ScreensChanged(object? sender, EventArgs e) => PutBack();   // a resolution, scaling or taskbar change, or a screen added or taken away

    /// <summary>Starts moving the window with the pointer; tests replace it to see that a press started a drag.</summary>
    internal Action<Avalonia.Input.PointerPressedEventArgs> Move { get; set; }

    /// <summary>The background opacity's range (Settings: 30 to 100 percent, in steps of 5).</summary>
    public const int OpacityMin = 30, OpacityStep = 5;

    private static double BackOpacity(AppHost h) => Math.Clamp(h.S.Settings.WidgetOpacity, OpacityMin, 100) / 100.0;

    /// <summary>Builds the rows again from the latest readings and applies the settings.</summary>
    public void Update()
    {
        Topmost = _h.S.Settings.WidgetOnTop;
        WidgetLook.Apply(this, _h.S.Settings);
        _back.Opacity = IsPointerOver ? 1 : BackOpacity(_h);
        _body.Content = Rows(_h.WidgetApps());
    }

    /// <summary>
    /// The place it was left (<see cref="Services.WidgetPlacement"/>): the same gap from the same side of that screen's work area, or of the nearest
    /// screen when it is gone; the first time, the top right of the screen. Called again when it changes size or the screens change.
    /// </summary>
    private void PutBack()
    {
        var p = _h.S.State.WidgetPosition;
        var all = Screens.All;
        var i = p == null ? -1 : Services.WidgetPlacement.Screen([.. all.Select(s => Pixels(s.WorkingArea))], new(p.ScreenX, p.ScreenY, p.ScreenWidth, p.ScreenHeight));
        if (p == null || i < 0)
        {
            TopRight();
            return;
        }

        var screen = all[i];
        var k = screen.Scaling;
        var area = Pixels(screen.WorkingArea);
        var (x, y) = Services.WidgetPlacement.Restore(p, Bounds.Width, Bounds.Height, new(area.X / k, area.Y / k, area.Width / k, area.Height / k));
        _placing = true;   // not a move by the user: the saved anchor stays as it is
        Position = new PixelPoint((int)Math.Round(x * k), (int)Math.Round(y * k));
        _placing = false;
    }

    private bool _placing;

    /// <summary>Where it shows the first time: the top right of the main screen's work area, <see cref="Space.XL"/> from its edges.</summary>
    private void TopRight()
    {
        if (Screens.Primary is not { } screen)
        {
            return;
        }

        var a = screen.WorkingArea;
        var k = screen.Scaling;
        Position = new PixelPoint(a.Right - (int)Math.Ceiling((Bounds.Width + Space.XL) * k), a.Y + (int)Math.Ceiling(Space.XL * k));
    }

    /// <summary>Whether it sits in the right half of its screen (its settings open aligned to its right edge, else its left).</summary>
    internal bool OnTheRight => (Screens.ScreenFromWindow(this) ?? Screens.Primary) is not { } s || Position.X + Bounds.Width * s.Scaling / 2 >= s.WorkingArea.X + s.WorkingArea.Width / 2.0;

    private static Services.Box Pixels(PixelRect r) => new(r.X, r.Y, r.Width, r.Height);

    private void SavePlace()
    {
        _save.Stop();
        if ((Screens.ScreenFromWindow(this) ?? Screens.Primary) is not { } screen)
        {
            return;
        }

        var a = screen.WorkingArea;
        var k = screen.Scaling;
        var place = Services.WidgetPlacement.Save(new(Position.X / k, Position.Y / k, Bounds.Width, Bounds.Height), new(a.X / k, a.Y / k, a.Width / k, a.Height / k));
        place.ScreenX = a.X;
        place.ScreenY = a.Y;
        place.ScreenWidth = a.Width;
        place.ScreenHeight = a.Height;
        _h.S.State.WidgetPosition = place;
        Services.StateStore.Save(_h.S.State);
    }
}
