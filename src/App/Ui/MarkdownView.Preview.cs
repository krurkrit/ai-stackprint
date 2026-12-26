// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>A whole Markdown file drawn as VS Code's preview shows it (see <see cref="MarkdownPreview"/>). "#heading" links scroll to their heading.</summary>
internal static partial class MarkdownView
{
    private sealed record Page(Action<string> Link, Pictures From, Dictionary<string, Control> Ids);

    public static Control Preview(string md, Action<string> link, Pictures from)
    {
        var ids = new Dictionary<string, Control>(StringComparer.OrdinalIgnoreCase);
        void Follow(string url)
        {
            if (!url.StartsWith('#'))
            {
                link(url);
            }
            else if (ids.TryGetValue(Uri.UnescapeDataString(url[1..]), out var target))
            {
                target.BringIntoView();
            }
        }

        var nodes = MarkdownPreview.Parse(md);
        var doc = Blocks(nodes, new(Follow, from, ids), Space.L);
        if (!from.Web && from.Allow is { } allow && nodes.Any(HasWebImage))
        {
            doc.Children.Insert(0, Row(Txt(T.Get("file.webImages"), TextSize.Description, false, Muted),
                Btn(T.Get("appearance.webImages"), allow, false, "open")));
        }

        return doc;
    }

    private static bool HasWebImage(MdNode n) => n.Runs.Any(r => r.Image is { } i && WebImages.IsWeb(i.Source)) || n.Children.Any(HasWebImage);

    private static StackPanel Blocks(IReadOnlyList<MdNode> nodes, Page page, double spacing)
    {
        var sp = new StackPanel { Spacing = spacing };
        sp.Children.AddRange(nodes.Select(n => Node(n, page)));
        return sp;
    }

    private static Control Node(MdNode n, Page page)
    {
        switch (n.Kind)
        {
            case MdNodeKind.Heading:
                var title = Flow(n.Runs, n.Level switch { 1 => TextSize.Title, 2 => TextSize.Subtitle, _ => TextSize.Body }, Heading, page);
                var heading = new StackPanel { Spacing = Space.S, Margin = new Thickness(0, Space.S, 0, 0), Children = { title } };
                if (n.Level <= 2)
                {
                    heading.Children.Add(Line());
                }

                page.Ids.TryAdd(n.Info, heading);
                return heading;
            case MdNodeKind.Code:
                return ReadableLog.Code(n.Code, n.Info);
            case MdNodeKind.Quote:
                return new Border
                {
                    BorderThickness = new Thickness(Space.XS, 0, 0, 0),
                    Padding = new Thickness(Space.L, 0, 0, 0),
                    Child = Blocks(n.Children, page, Space.M)
                }.Themed(Border.BorderBrushProperty, BorderKey);
            case MdNodeKind.List:
                var list = new StackPanel { Spacing = Space.S, Margin = new Thickness(Space.M, 0, 0, 0) };
                list.Children.AddRange(n.Children.Select((item, i) => Item(item, n.Ordered ? $"{n.Level + i}." : "•", page)));
                return list;
            case MdNodeKind.Table when n.Children.Count > 0:
                return TableOf(n, page);
            case MdNodeKind.Rule:
                return Line();
            default:
                return Flow(n.Runs, TextSize.Body, Body, page);
        }
    }

    private static Border Line() => new Border { Height = Stroke.Thin }.Themed(Border.BackgroundProperty, BorderKey);

    private static Grid Item(MdNode item, string mark, Page page)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = Space.M };
        var body = Blocks(item.Children, page, Space.S);
        Grid.SetColumn(body, 1);
        g.Children.Add(item.Done is { } done ? TaskBox(done) : Txt(mark, TextSize.Body, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Top));
        g.Children.Add(body);
        return g;
    }

    /// <summary>A task's box, drawn: the ☑ character would show as a colored emoji.</summary>
    private static Border TaskBox(bool done) => new Border
    {
        Width = IconSize.S,
        Height = IconSize.S,
        CornerRadius = new CornerRadius(Radius.M),
        BorderThickness = new Thickness(Stroke.Thin),
        Margin = new Thickness(0, Space.XXS, 0, 0),
        VerticalAlignment = VerticalAlignment.Top,
        Child = done ? Txt("✓", TextSize.Description, true).With(t =>
        {
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
        }) : null
    }.Themed(Border.BorderBrushProperty, Muted);

    private static Control TableOf(MdNode table, Page page)
    {
        var rows = table.Children;
        var n = rows.Max(r => r.Children.Count);
        var cols = Enumerable.Range(0, n).Select(i => new Col(i < rows[0].Children.Count ? string.Concat(rows[0].Children[i].Runs.Select(r => r.Text)) : "", "1*")).ToArray();
        return Table.Build(cols, rows.Skip(1).Select(r => new TableRow([.. Enumerable.Range(0, n)
            .Select(i => Flow(i < r.Children.Count ? r.Children[i].Runs : [], TextSize.TableCell, Body, page))])));
    }

    /// <summary>A block's text with its images: text alone is one selectable block; with images, text and pictures wrap side by side.</summary>
    private static Control Flow(IReadOnlyList<MdRun> runs, double size, Avalonia.Media.FontWeight weight, Page page)
    {
        if (runs.All(r => r.Image == null))
        {
            return Rich(() => runs, size, weight, page.Link);
        }

        var row = new WrapPanel { ItemSpacing = Space.S, LineSpacing = Space.S };
        var text = new List<MdRun>();
        void Flush()
        {
            if (text.Any(r => r.Text.Trim() != ""))
            {
                var part = text.ToList();
                row.Children.Add(Rich(() => part, size, weight, page.Link));
            }

            text.Clear();
        }
        foreach (var run in runs)
        {
            if (run.Image is { } image)
            {
                Flush();
                row.Children.Add(Picture(image, page.From, page.Link));
            }
            else
            {
                text.Add(run);
            }
        }

        Flush();
        return row;
    }
}
