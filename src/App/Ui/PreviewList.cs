// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>A list of files with the chosen one rendered beside it (a project's memory and plans). Read-only: Open file opens it in the user's own editor.</summary>
internal static class PreviewList
{
    /// <summary>A file in the list.</summary>
    /// <param name="Title">Its name, or the title inside it.</param>
    /// <param name="Tag">A small label after the title; empty for none.</param>
    /// <param name="Detail">Makes the line under the title.</param>
    /// <param name="Date">Shown at the right of the title.</param>
    internal sealed record Entry(string Path, string Title, string Tag, Func<Control> Detail, DateTime Date);

    /// <param name="chosen">The path to start on; the first file when it is not in the list.</param>
    /// <param name="choose">Told the path of each file chosen, to start on it the next time.</param>
    public static Control Build(IReadOnlyList<Entry> entries, string? chosen, Action<string> choose)
    {
        var list = new StackPanel { Spacing = Space.XS };
        var preview = new ContentControl();
        void Show(string path)
        {
            choose(path);
            list.Children.Clear();
            foreach (var e in entries)
            {
                list.Children.Add(Row(e, e.Path == path, () => Show(e.Path)));
            }

            preview.Content = Preview(entries.First(e => e.Path == path), target =>
            {
                if (entries.FirstOrDefault(e => ProjectStore.Same(e.Path, target)) is { } linked)
                {
                    Show(linked.Path);
                }
            });
        }

        Show((entries.FirstOrDefault(e => e.Path == chosen) ?? entries[0]).Path);
        var side = new ScrollViewer { Content = list, MaxHeight = Heights.ViewerL };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,3*"), ColumnSpacing = Space.XL };
        Grid.SetColumn(preview, 1);
        grid.Children.Add(side);
        grid.Children.Add(preview);
        return grid;
    }

    private static Border Row(Entry e, bool selected, Action click)
    {
        var date = Txt(T.Date(e.Date, e.Date.Year == DateTime.Today.Year ? "date.day" : "date.dayYear"), TextSize.Description, false, Muted);
        DockPanel.SetDock(date, Dock.Right);
        var title = new WrapPanel { ItemSpacing = Space.M, Children = { Txt(e.Title, TextSize.Body, true) } };
        if (e.Tag.Length > 0)
        {
            title.Children.Add(Txt(e.Tag, TextSize.Description, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center));
        }

        var row = new Border
        {
            Padding = new Thickness(Space.L, Space.M),
            CornerRadius = new CornerRadius(Radius.M),
            Background = Avalonia.Media.Brushes.Transparent,
            Cursor = Hand,
            Child = new StackPanel { Spacing = Space.XXS, Children = { new DockPanel { HorizontalSpacing = Space.M, Children = { date, title } }, e.Detail() } }
        };
        if (selected)
        {
            row.Themed(Border.BackgroundProperty, Selected);
        }
        else
        {
            row.Hover();
        }

        row.PointerReleased += (_, a) => { if (a.InitialPressMouseButton == Avalonia.Input.MouseButton.Left && !a.Handled) { click(); } };
        row.Keys(click);
        return row;
    }

    private static Border Preview(Entry e, Action<string> open)
    {
        var button = Btn(T.Get("common.openFile"), () => PathUtil.OpenFile(e.Path), false, "open");
        DockPanel.SetDock(button, Dock.Right);
        var head = new DockPanel { HorizontalSpacing = Space.M, Children = { button, Title(e.Title, TextSize.Body).With(t => { t.VerticalAlignment = VerticalAlignment.Center; t.TextWrapping = Avalonia.Media.TextWrapping.Wrap; }) } };
        var file = FileView.Open(e.Path, false, link => Follow(e.Path, link, open));
        file.MaxHeight = Heights.Viewer;
        return new Border
        {
            BorderThickness = new Thickness(Stroke.Thin),
            CornerRadius = new CornerRadius(Radius.L),
            Padding = new Thickness(Space.XL),
            Child = new StackPanel { Spacing = Space.L, Children = { head, file } }
        }.Themed(Border.BorderBrushProperty, BorderKey);
    }

    /// <summary>A web link opens in the browser; a link to a file beside this one goes to <paramref name="open"/>.</summary>
    private static void Follow(string from, string link, Action<string> open)
    {
        if (SkillDoc.IsExternal(link))
        {
            PathUtil.OpenFile(link);
        }
        else if (SkillDoc.Resolve(Path.GetDirectoryName(from) ?? from, from, link) is { } target)
        {
            open(target);
        }
    }
}
