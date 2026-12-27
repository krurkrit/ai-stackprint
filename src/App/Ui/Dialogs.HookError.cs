// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class Dialogs
{
    /// <summary>How a hook failed the last time: when, its exit code and what it printed, read from the session log now (it is not kept), with a button to that session.</summary>
    public static Task HookError(Ctx x, Hook hook, ItemUse last)
    {
        Window? w = null;
        var host = new ContentControl();
        Busy.Into(host, T.Get("uses.reading"), _ => new[] { Services.HookError.Last(last.Session, last.HookParts.Event, [last.HookParts.Command]) }, found => found[0] is { } error ? Shown(error) : Txt(T.Get("uses.error.gone")));
        var body = new StackPanel { Spacing = Space.L, Children = { Mono(hook.What), host } };
        w = Shell(T.Get("uses.error.title", ("event", hook.EventLabel)), body,
            Btn(T.Get("uses.error.show"), () =>
            {
                w!.Close();
                x.OpenSession(hook.Apps[0], last.Session);
            }), Btn(T.Get("common.close"), () => w!.Close(), true).With(b => b.IsCancel = true));
        return w.ShowDialog(x.Owner);
    }

    private static StackPanel Shown(HookError error)
    {
        var sp = new StackPanel
        {
            Spacing = Space.M,
            Children = { Txt(error.ExitCode is { } code ? T.Get("uses.error.code", ("time", TimeText.Of(error.At)), ("code", code)) : T.Get("uses.error.time", ("time", TimeText.Of(error.At))), TextSize.Body, true) }
        };
        if (error.Output != "")
        {
            sp.Children.Add(new ScrollViewer { MaxHeight = Heights.List, Content = Mono(error.Output) });
        }

        return sp;
    }
}
