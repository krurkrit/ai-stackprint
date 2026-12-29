// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using static AiStackprint.Services.ServerTestResult;
using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Test cell of a server's row: starts a test, shows it running, then what it found and a button to test again. It follows a running test by itself.</summary>
internal static class ServerTestCell
{
    public static Control Build(Ctx x, McpServer s) => s.Kind == "MCP" ? Live(x, () => (x.Tests.Result(s), x.Tests.Running(s) != null), () => Said(x, s)) : Txt("–", TextSize.TableCell, false, Muted);

    private static int Seconds(Ctx x, McpServer s) => Math.Max(1, (int)(x.Tests.Running(s)?.TotalSeconds ?? 0));

    /// <summary>Drawn again only when its own state changes: a button replaced between press and release would lose the click.</summary>
    private static ContentControl Live<TState>(Ctx x, Func<TState> state, Func<Control> draw)
    {
        var shown = state();
        var host = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
        void Draw()
        {
            shown = state();
            host.Content = draw();
        }

        void Changed()
        {
            if (!EqualityComparer<TState>.Default.Equals(shown, state()))
            {
                Draw();
            }
        }

        host.AttachedToVisualTree += (_, _) =>
        {
            x.Tests.Changed += Changed;
            Draw();
        };
        host.DetachedFromVisualTree += (_, _) => x.Tests.Changed -= Changed;
        return host;
    }

    private static Control Said(Ctx x, McpServer s)
    {
        void Test() => Fire.Forget(x.Tests.Start(s));
        if (x.Tests.Running(s) != null)
        {
            // Only the seconds are drawn again as they pass: the stop button stays under the pointer
            return WithButton(Live(x, () => Seconds(x, s), () => Time(Seconds(x, s))), IconBtn("stop", T.Get("serverTest.stop"), () => x.Tests.Stop(s)));
        }

        if (x.Tests.Result(s) is not { } r)
        {
            return Link("play", Accent, T.Get("serverTest.test"), T.Get("serverTest.test.tip"), Test);
        }

        var (icon, color, text) = r.Is switch
        {
            Outcome.Works => ("checkmark", SuccessKey, T.Get("serverTest.tools", ("count", r.Tools.Count))),
            Outcome.SignIn => ("warning", WarningKey, T.Get("serverTest.signInFirst")),
            Outcome.NoAnswer => ("dismiss", ErrorKey, T.Get("serverTest.didNotAnswer")),
            Outcome.NotConnected => ("dismiss", ErrorKey, T.Get("serverTest.notConnected")),
            _ => ("dismiss", ErrorKey, T.Get("serverTest.notStarted"))
        };
        var tip = r.Is == Outcome.Works ? T.Get("serverTest.works", ("time", UseTimes.Text(r.Ms))) : r.Text is { } why ? T.Get(why) : null;
        return WithButton(Link(icon, color, text, tip, () => Fire.Forget(Dialogs.ServerTestFound(x, s, r))), IconBtn("arrow_sync", T.Get("serverTest.again"), Test));
    }

    private static Control Time(int seconds)
    {
        var time = T.Get("time.span.seconds", ("seconds", seconds));
        var c = Busy.Inline(true, time);
        ToolTip.SetTip(c, T.Get("serverTest.testing", ("time", time)));
        return c;
    }

    private static Border Link(string icon, string iconColor, string text, string? tip, Action open)
    {
        var b = new Border
        {
            Background = Avalonia.Media.Brushes.Transparent,
            Cursor = Hand,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Child = Beside(Icon(icon, IconSize.S).Themed(TextElement.ForegroundProperty, iconColor), Txt(text, TextSize.TableCell, false, Accent).With(t => t.VerticalAlignment = VerticalAlignment.Center))
        };
        ToolTip.SetTip(b, tip);
        b.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton == Avalonia.Input.MouseButton.Left)
            {
                open();
            }
        };
        return b.Keys(open);
    }

    private static Grid WithButton(Control said, Button button) => new()
    {
        ColumnDefinitions = new ColumnDefinitions("*,Auto"),
        Children = { said, button.With(b => Grid.SetColumn(b, 1)) }
    };
}
