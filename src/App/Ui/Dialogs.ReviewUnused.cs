// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class Dialogs
{
    /// <summary>A server or plugin to choose. <paramref name="Button"/> and <paramref name="Open"/>: in place of the check box, for one that is not removed here.</summary>
    internal sealed record Unused(string Name, string Detail, string? Button = null, Action? Open = null);

    /// <summary>
    /// Remove unused servers or plugins: a check box for each, nothing ticked at first; what will be done shows under the list once something is.
    /// </summary>
    /// <param name="what">The commands or lines for the ticked ones (their positions); null when it cannot be done.</param>
    /// <param name="ok">The text of the button that removes, by the number ticked.</param>
    /// <param name="done">Gets the ticked ones, or null on Cancel.</param>
    internal static Window ReviewUnusedChoice(string title, string text, IReadOnlyList<Unused> rows, Func<IReadOnlyList<int>, Control?> what, string note, Func<int, string> ok, Action<IReadOnlyList<int>?> done)
    {
        Window? w = null;
        var boxes = new List<(CheckBox Box, int At)>();
        List<int> Ticked() => [.. boxes.Where(b => b.Box.IsChecked == true).Select(b => b.At)];
        void End(IReadOnlyList<int>? chosen)
        {
            done(chosen);
            w!.Close(chosen != null);
        }

        var remove = DangerBtn(T.Get("actions.remove"), () => End(Ticked()));
        var shown = new ContentControl { IsVisible = false };
        void Changed()
        {
            var ticked = Ticked();
            var plan = ticked.Count == 0 ? null : what(ticked);
            shown.Content = plan ?? (ticked.Count == 0 ? null : Txt(T.Get("health.unused.changed")));
            shown.IsVisible = ticked.Count > 0;
            remove.IsEnabled = plan != null;
            remove.Content = ticked.Count == 0 ? T.Get("actions.remove") : ok(ticked.Count);
        }

        var list = new StackPanel();
        foreach (var (at, r) in rows.Index())
        {
            var name = new StackPanel { Children = { Txt(r.Name, TextSize.Body, true), Txt(r.Detail, TextSize.Description, false, Muted) } };
            if (r.Open is { } open)
            {
                var button = Btn(r.Button!, () =>
                {
                    End(null);
                    open();
                }).With(b => b.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center);
                DockPanel.SetDock(button, Dock.Right);
                list.Children.Add(new DockPanel { Margin = new Thickness(Space.XXXL + Space.XS, Space.XS, Space.L, Space.XS), Children = { button, name } });
                continue;
            }

            var box = new CheckBox { Margin = new Thickness(0, Space.XS, Space.L, Space.XS), Content = name };
            Avalonia.Automation.AutomationProperties.SetName(box, r.Name);
            box.IsCheckedChanged += (_, _) => Changed();
            boxes.Add((box, at));
            list.Children.Add(box);
        }

        Changed();
        var body = new StackPanel { Spacing = Space.L, Children = { Txt(text), new ScrollViewer { MaxHeight = Heights.ViewerS, Content = list }, shown } };
        if (boxes.Count > 0)
        {
            body.Children.Add(Txt(note, TextSize.Description, false, Muted));
        }

        w = boxes.Count > 0
            ? Shell(title, body, Btn(T.Get("common.cancel"), () => End(null)).With(b => b.IsCancel = true), remove)
            : Shell(title, body, Btn(T.Get("common.close"), () => End(null)).With(b => b.IsCancel = true));
        return w;
    }

    /// <summary>"Runs, one after the other" and the commands.</summary>
    internal static Control Commands(IEnumerable<IReadOnlyList<string>> commands) => Titled(T.Get("health.unused.runs"), new Border
    {
        Padding = new Thickness(Space.L, Space.M),
        CornerRadius = new CornerRadius(Radius.M),
        BorderThickness = new Thickness(Stroke.Thin),
        Child = new ScrollViewer { MaxHeight = Heights.ViewerS / 2, Content = Mono(string.Join('\n', commands.Select(c => string.Join(' ', c)))) }
    }.Themed(Border.BorderBrushProperty, BorderKey));

    /// <summary>The file, how much shorter it gets, and the lines.</summary>
    internal static Control FileChange(string path, int removed, IReadOnlyList<RemovalPreview.Line> lines)
    {
        var file = ContextBudget.Inside(path, PathUtil.Home) ? "~" + Path.DirectorySeparatorChar + Path.GetRelativePath(PathUtil.Home, path) : path;
        return Titled(removed > 0 ? T.Get("health.hooks.remove.lines", ("file", file), ("count", removed)) : file, ChangedLines(lines));
    }

    private static StackPanel Titled(string title, Control body) => new() { Spacing = Space.S, Children = { Txt(title, TextSize.Description, false, Muted), body } };
}
