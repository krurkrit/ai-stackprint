// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using static AiStackprint.Services.ServerTestResult;
using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class Dialogs
{
    /// <summary>"Start this server?" or "Connect to this server?": what runs or is asked, and the names of the values it gets. Asked before every test.</summary>
    internal static async Task<bool> AskServerTest(Ctx x, McpServer s, ServerDefinition d)
    {
        var start = d.Address == null;
        var body = new StackPanel { Spacing = Space.L, Children = { Txt(T.Get(start ? "serverTest.start.text" : "serverTest.connect.text")), Titled(T.Get(start ? "serverTest.start.runs" : "serverTest.connect.address"), Boxed(s.What)) } };
        if (d.NotPinned)
        {
            var warning = Txt(T.Get("serverTest.start.notPinned"));
            Grid.SetColumn(warning, 1);
            body.Children.Add(new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*"),
                ColumnSpacing = Space.M,
                Children = { Icon("warning", IconSize.S).Themed(TextElement.ForegroundProperty, WarningKey).With(i => i.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top), warning }
            });
        }

        if (s is { Level: "Project", Project: { } project })
        {
            body.Children.Add(Txt(T.Get(start ? "serverTest.start.project" : "serverTest.connect.project", ("project", Ctx.ProjectName(project)), ("file", s.File))));
        }

        var names = string.Join(", ", (start ? d.Environment : d.Headers).Keys);
        if (names.Length > 0)
        {
            body.Children.Add(Txt(T.Get(start ? "serverTest.start.values" : "serverTest.connect.headers", ("names", names))));
        }

        if (!start)
        {
            body.Children.Add(Txt(T.Get("serverTest.connect.signIn")));
        }

        Window? w = null;
        w = Shell(T.Get(start ? "serverTest.start.title" : "serverTest.connect.title"), body, Btn(T.Get("common.cancel"), () => w!.Close(false)).With(b => b.IsCancel = true),
            Btn(T.Get(start ? "serverTest.start.button" : "serverTest.connect.button"), () => w!.Close(true), true));
        return await w.ShowDialog<bool>(x.Owner);
    }

    /// <summary>What a test found: the tools of a server that works, or why it does not and what its program wrote last.</summary>
    internal static async Task ServerTestFound(Ctx x, McpServer s, ServerTestResult r)
    {
        Window? w = null;
        var close = Btn(T.Get("common.close"), () => w!.Close(), true).With(b => b.IsCancel = true);
        if (r.Is == Outcome.Works)
        {
            w = Shell(T.Get("serverTest.works.title", ("server", s.Name)), Works(s, r), close);
        }
        else
        {
            var body = new StackPanel { Spacing = Space.L, Children = { Txt(T.Said(r.Text)) } };
            if (r.Output.Length > 0)
            {
                body.Children.Add(Titled(T.Get("serverTest.output"), Boxed(r.Output)));
            }

            body.Children.Add(Txt(T.Get("serverTest.unchanged"), TextSize.Description, false, Muted));
            var title = r.Is switch
            {
                Outcome.SignIn => "serverTest.needsSignIn.title",
                Outcome.NoAnswer => "serverTest.didNotAnswer.title",
                Outcome.NotConnected => "serverTest.notConnected.title",
                _ => "serverTest.notStarted.title"
            };
            w = Shell(T.Get(title, ("server", s.Name)), body, Btn(T.Get("common.openFile"), () => PathUtil.OpenFile(s.File)), Btn(T.Get("serverTest.again"), () =>
            {
                w!.Close();
                Fire.Forget(x.Tests.Start(s));
            }), close);
        }

        await w.ShowDialog(x.Owner);
    }

    private static StackPanel Works(McpServer s, ServerTestResult r)
    {
        var tiles = new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.M };
        tiles.Children.Add(UsageCard.Stat(T.Get(s.What.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? "serverTest.time.address" : "serverTest.time"), UseTimes.Text(r.Ms)));
        tiles.Children.Add(UsageCard.Stat(T.Get("serverTest.toolCount"), r.Tools.Count.ToString("N0")));
        tiles.Children.Add(UsageCard.Stat(T.Get("serverTest.tokens"), "~" + r.Tokens.ToString("N0")));
        var body = new StackPanel { Spacing = Space.L, Children = { tiles } };
        if (r.Tools.Count == 0)
        {
            body.Children.Add(Txt(T.Get("serverTest.noTools")));
        }
        else
        {
            var list = new StackPanel();
            foreach (var t in r.Tools)
            {
                var tool = new StackPanel { Children = { Txt(t.Name, TextSize.Body, true) } };
                if (t.Description.Length > 0)
                {
                    tool.Children.Add(Txt(t.Description, TextSize.Description, false, Muted));
                }

                list.Children.Add(new Border { BorderThickness = new Thickness(0, Stroke.Thin, 0, 0), Padding = new Thickness(0, Space.M, Space.XL, Space.M), Child = tool }.Themed(Border.BorderBrushProperty, BorderKey));
            }

            body.Children.Add(new ScrollViewer { MaxHeight = Heights.ViewerS, Content = list });
        }

        body.Children.Add(Txt(T.Get("serverTest.elsewhere"), TextSize.Description, false, Muted));
        return body;
    }

    private static Border Boxed(string text) => new Border
    {
        Padding = new Thickness(Space.L, Space.M),
        CornerRadius = new CornerRadius(Radius.M),
        Child = new ScrollViewer { MaxHeight = Heights.ViewerS / 2, Content = Mono(text) }
    }.Themed(Border.BackgroundProperty, Subtle);
}
