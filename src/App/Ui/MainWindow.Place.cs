// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace AiStackprint.Ui;

/// <summary>
/// The window opens where it was left: the same size and the same gap from the same side of that screen (<see cref="WidgetPlacement"/>, as the
/// widget), maximized or full screen if it was. Minimized is not kept: it opens as it was before.
/// </summary>
internal partial class MainWindow
{
    private DispatcherTimer? _placeSave;

    private void KeepPlace()
    {
        PutBackPlace();
        // After a pause, not on each step of a drag: while maximizing, the new position can arrive before the new state does
        _placeSave = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _placeSave.Tick += (_, _) => SavePlace();
        PositionChanged += (_, _) => Later();
        PropertyChanged += (_, e) =>
        {
            if (e.Property == ClientSizeProperty || e.Property == WindowStateProperty)
            {
                Later();
            }
        };

        void Later()
        {
            _placeSave.Stop();
            _placeSave.Start();
        }
    }

    private void PutBackPlace()
    {
        if (_s.State.MainPosition is not { Width: > 0, Height: > 0 } p)
        {
            return;
        }

        var all = Screens.All;
        var i = WidgetPlacement.Screen([.. all.Select(s => new Box(s.WorkingArea.X, s.WorkingArea.Y, s.WorkingArea.Width, s.WorkingArea.Height))],
            new(p.ScreenX, p.ScreenY, p.ScreenWidth, p.ScreenHeight));
        if (i >= 0)
        {
            var screen = all[i];
            var k = screen.Scaling;
            var a = screen.WorkingArea;
            var area = new Box(a.X / k, a.Y / k, a.Width / k, a.Height / k);
            Width = Math.Max(MinWidth, Math.Min(p.Width, area.Width));
            Height = Math.Min(p.Height, area.Height);
            var (x, y) = WidgetPlacement.Restore(p, Width, Height, area);
            WindowStartupLocation = WindowStartupLocation.Manual;
            Position = new PixelPoint((int)Math.Round(x * k), (int)Math.Round(y * k));
        }

        // After the position, so it fills the screen it was on
        _beforeFullScreen = p.Maximized ? WindowState.Maximized : WindowState.Normal;
        WindowState = p.FullScreen ? WindowState.FullScreen : _beforeFullScreen;
    }

    private void SavePlace()
    {
        _placeSave?.Stop();
        if (!IsVisible || WindowState == WindowState.Minimized || (Screens.ScreenFromWindow(this) ?? Screens.Primary) is not { } screen)
        {
            return;
        }

        var old = _s.State.MainPosition;
        MainPlace place;
        if (WindowState == WindowState.Normal)
        {
            var a = screen.WorkingArea;
            var k = screen.Scaling;
            var at = WidgetPlacement.Save(new(Position.X / k, Position.Y / k, ClientSize.Width, ClientSize.Height), new(a.X / k, a.Y / k, a.Width / k, a.Height / k));
            place = new MainPlace
            {
                AnchorX = at.AnchorX,
                OffsetX = at.OffsetX,
                AnchorY = at.AnchorY,
                OffsetY = at.OffsetY,
                ScreenX = a.X,
                ScreenY = a.Y,
                ScreenWidth = a.Width,
                ScreenHeight = a.Height,
                Width = ClientSize.Width,
                Height = ClientSize.Height
            };
        }
        else
        {
            // Maximized or full screen: the size to go back to stays; only the screen it fills is new
            place = old ?? new MainPlace { Width = StartWidth, Height = StartHeight, AnchorX = "Center", AnchorY = "Center" };
            var a = screen.WorkingArea;
            (place.ScreenX, place.ScreenY, place.ScreenWidth, place.ScreenHeight) = (a.X, a.Y, a.Width, a.Height);
        }

        place.FullScreen = WindowState == WindowState.FullScreen;
        place.Maximized = WindowState == WindowState.Maximized || (place.FullScreen && _beforeFullScreen == WindowState.Maximized);
        _s.State.MainPosition = place;
        StateStore.Save(_s.State);
    }
}
