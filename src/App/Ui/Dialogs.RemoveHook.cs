// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class Dialogs
{
    /// <summary>Asks to take a hook out of its file, with the exact lines that go. The dialog closes with true when confirmed.</summary>
    internal static Window RemoveHookAsk(Ctx x, Hook hook, HookRemoval.Change change)
    {
        Window? w = null;
        var file = ContextBudget.Inside(change.Path, PathUtil.Home) ? "~" + Path.DirectorySeparatorChar + Path.GetRelativePath(PathUtil.Home, change.Path) : change.Path;
        var body = new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt(T.Get("health.hooks.remove.text", ("app", string.Join(", ", hook.Apps.Select(x.AppName))), ("event", hook.EventLabel))),
                new StackPanel
                {
                    Spacing = Space.S,
                    Children =
                    {
                        Txt(change.Removed > 0 ? T.Get("health.hooks.remove.lines", ("file", file), ("count", change.Removed)) : file, TextSize.Description, false, Muted),
                        ChangedLines(change.Lines)
                    }
                },
                Txt(T.Get("health.hooks.remove.backup"))
            }
        };
        w = Shell(T.Get("health.hooks.remove.title"), body, Btn(T.Get("common.cancel"), () => w!.Close(false)).With(b => b.IsCancel = true), DangerBtn(T.Get("health.hooks.remove.ok"), () => w!.Close(true)));
        return w;
    }

    public static Task<bool> RemoveHook(Ctx x, Hook hook, HookRemoval.Change change) => RemoveHookAsk(x, hook, change).ShowDialog<bool>(x.Owner);

    /// <summary>The lines with their numbers, less the indent they share; those that go and come are tinted as in the side-by-side diff.</summary>
    private static Border ChangedLines(IReadOnlyList<HookRemoval.PreviewLine> lines)
    {
        var indent = lines.Where(l => l.Text.Trim() != "").Min(l => l.Text.Length - l.Text.TrimStart().Length);
        var rows = new StackPanel { Margin = new Thickness(0, 0, 0, Space.L) };   // the sideways scroll bar is drawn over the last line otherwise
        foreach (var l in lines)
        {
            Control[] cells =
            [
                Mono(l.Number?.ToString(CultureInfo.InvariantCulture) ?? "").Themed(TextBlock.ForegroundProperty, Muted).With(t => t.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right),
                Mono(l.Kind switch { '-' => "−", '+' => "+", _ => "" }),
                Mono(l.Text.Length > indent ? l.Text[indent..] : "")
            ];
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*") { [0] = { MinWidth = Space.XXXL }, [1] = { MinWidth = Space.L } }, ColumnSpacing = Space.S };
            for (var i = 0; i < cells.Length; i++)
            {
                ((TextBlock)cells[i]).TextWrapping = Avalonia.Media.TextWrapping.NoWrap;
                Grid.SetColumn(cells[i], i);
                row.Children.Add(cells[i]);
            }

            var line = new Border { Child = row, Padding = new Thickness(Space.S, Space.XXS) };
            rows.Children.Add(l.Kind == ' ' ? line : line.Themed(Border.BackgroundProperty, l.Kind == '-' ? DiffRemoved : DiffAdded));
        }

        return new Border
        {
            BorderThickness = new Thickness(Stroke.Thin),
            CornerRadius = new CornerRadius(Radius.M),
            ClipToBounds = true,
            Child = new ScrollViewer { MaxHeight = Heights.Viewer, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, Content = rows }
        }.Themed(Border.BorderBrushProperty, BorderKey);
    }
}
