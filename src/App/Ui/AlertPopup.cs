// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// A limit alert in our own small window at the bottom right, where no system notifier can be reached (macOS and Linux for now, and Windows when a toast fails).
/// It looks like docs/mockups/tray-alerts.png; several stack upward, and each closes 10 seconds after the pointer last left it.
/// </summary>
internal sealed class AlertPopup : Window
{
    public static readonly TimeSpan Stay = TimeSpan.FromSeconds(10);
    private static readonly List<AlertPopup> _open = [];
    private readonly DispatcherTimer _timer;

    private AlertPopup(Alert a, Action<string> message)
    {
        Title = "AI Stackprint";
        WindowDecorations = WindowDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        SizeToContent = SizeToContent.Height;
        Width = Widths.Widget;
        CanResize = false;
        ShowInTaskbar = false;
        Topmost = true;
        ShowActivated = false;
        Content = TrayNotice.Card(Body(a, m =>
        {
            message(m);
            Close();
        }));
        _timer = new DispatcherTimer(Stay, DispatcherPriority.Background, (_, _) => Close());
        PointerEntered += (_, _) => _timer.Stop();
        PointerExited += (_, _) => _timer.Start();
        Opened += (_, _) =>
        {
            Stack();
            _timer.Start();
        };
        Closed += (_, _) =>
        {
            _timer.Stop();
            _open.Remove(this);
            Stack();
        };
    }

    public static void Show(Alert a, Action<string> message)
    {
        var p = new AlertPopup(a, message);
        _open.Add(p);
        p.Show();
    }

    /// <summary>The content: a header of only the app logo and "AI Stackprint"; then only the alert (title, text), its Open button (a sign-in alert) and Pause. A click on it opens the app's page. Also drawn by the screenshot tests.</summary>
    public static StackPanel Body(Alert a, Action<string> message)
    {
        var head = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Space.M,
            Margin = new Thickness(0, 0, 0, Space.XS),
            Children =
            {
                new Image { Source = TrayIconArt.Logo(), Width = Sizes.NoticeIcon, Height = Sizes.NoticeIcon },
                Txt("AI Stackprint", TextSize.Description, false, Muted)
            }
        };
        var sp = new StackPanel { Spacing = Space.XXS, Children = { head, Txt(T.Get(a.Title), TextSize.Badge, true), Txt(T.Get(a.Text), TextSize.Description, false, Muted) } };
        if (a.Pause || a.Open != null)
        {
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Space.S, Margin = new Thickness(0, Space.XS, 0, 0) };
            if (T.Said(a.Open) is { Length: > 0 } label)
            {
                buttons.Children.Add(Btn(label, () => message(Notifier.OpenMessage(a))));
            }

            if (a.Pause)
            {
                buttons.Children.Add(Btn(T.Get("tray.pause"), () => message("pause")));
            }

            sp.Children.Add(buttons);
        }

        sp.Background = Brushes.Transparent;   // a click anywhere but the button opens the app's page, like a system notification
        sp.Cursor = Hand;
        sp.PointerReleased += (_, e) =>
        {
            if (!e.Handled)
            {
                message(Notifier.OpenMessage(a));
            }
        };

        return sp;
    }

    /// <summary>The newest at the bottom right; the others above it, <see cref="Space.M"/> apart.</summary>
    private static void Stack()
    {
        double above = 0;
        for (var i = _open.Count - 1; i >= 0; i--)
        {
            var p = _open[i];
            if ((p.Screens.ScreenFromWindow(p) ?? p.Screens.Primary) is not { } screen || p.Bounds.Height == 0)
            {
                continue;
            }

            var k = screen.Scaling;
            var area = screen.WorkingArea;
            p.Position = new PixelPoint(area.Right - (int)Math.Ceiling((p.Bounds.Width + Sizes.ScreenEdge) * k),
                area.Bottom - (int)Math.Ceiling((p.Bounds.Height + Sizes.ScreenEdge + above) * k));
            above += p.Bounds.Height + Space.M;
        }
    }
}
