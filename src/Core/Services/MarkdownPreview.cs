// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Extensions.EmphasisExtras;
using Markdig.Extensions.Tables;
using Markdig.Extensions.TaskLists;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

using Table = Markdig.Extensions.Tables.Table;

namespace AiStackprint.Services;

/// <summary>
/// A Markdown file as VS Code's preview reads it (CommonMark with GitHub's tables, task lists, strikethrough, bare links and heading ids),
/// as blocks for the app to draw. HTML goes through <see cref="MarkdownLite.FromHtmlKeepingImages"/> first and is otherwise shown as text.
/// </summary>
public static class MarkdownPreview
{
    private static readonly MarkdownPipeline _pipeline = new MarkdownPipelineBuilder()
        .UseAutoIdentifiers(AutoIdentifierOptions.GitHub)
        .UsePipeTables()
        .UseTaskLists()
        .UseEmphasisExtras(EmphasisExtraOptions.Strikethrough)
        .UseAutoLinks()
        .DisableHtml()
        .Build();

    public static List<MdNode> Parse(string md) => Blocks(Markdown.Parse(MarkdownLite.FromHtmlKeepingImages(md), _pipeline));

    private static List<MdNode> Blocks(ContainerBlock parent) => [.. parent.Select(Node).OfType<MdNode>()];

    private static MdNode? Node(Block block) => block switch
    {
        HeadingBlock h => new(MdNodeKind.Heading) { Level = h.Level, Info = h.GetAttributes().Id ?? "", Runs = Runs(h.Inline) },
        ThematicBreakBlock => new(MdNodeKind.Rule),
        CodeBlock c => new(MdNodeKind.Code) { Code = c.Lines.ToString(), Info = (c as FencedCodeBlock)?.Info ?? "" },
        QuoteBlock q => new(MdNodeKind.Quote) { Children = Blocks(q) },
        ListBlock l => new(MdNodeKind.List) { Ordered = l.IsOrdered, Level = int.TryParse(l.OrderedStart, out var n) ? n : 1, Children = Blocks(l) },
        ListItemBlock i => new(MdNodeKind.Item) { Done = Task(i), Children = Blocks(i) },
        Table t => new(MdNodeKind.Table) { Children = Blocks(t) },
        TableRow r => new(MdNodeKind.Row) { Children = Blocks(r) },
        TableCell c => new(MdNodeKind.Cell) { Runs = [.. c.OfType<LeafBlock>().SelectMany(p => Runs(p.Inline))] },
        LeafBlock { Inline: { } inline } => new(MdNodeKind.Paragraph) { Runs = Runs(inline) },
        _ => null   // link reference definitions
    };

    private static bool? Task(ListItemBlock item) => (item.FirstOrDefault() as LeafBlock)?.Inline?.FirstChild is TaskList t ? t.Checked : null;

    private static List<MdRun> Runs(ContainerInline? inline)
    {
        var res = new List<MdRun>();
        Walk(inline, new(""), res);
        return res;
    }

    private static void Walk(ContainerInline? parent, MdRun style, List<MdRun> res)
    {
        foreach (var i in parent ?? Enumerable.Empty<Inline>())
        {
            switch (i)
            {
                case LiteralInline t:
                    res.Add(style with { Text = t.Content.ToString() });
                    break;
                case CodeInline c:
                    res.Add(style with { Text = c.Content, Code = true });
                    break;
                case HtmlEntityInline e:
                    res.Add(style with { Text = e.Transcoded.ToString() });
                    break;
                case LineBreakInline b:
                    res.Add(style with { Text = b.IsHard ? "\n" : " " });
                    break;
                case AutolinkInline a:
                    res.Add(style with { Text = a.Url, Url = a.IsEmail ? "mailto:" + a.Url : a.Url });
                    break;
                case LinkInline { IsImage: true } img:
                    res.Add(style with { Image = new(AltOf(img), img.Url ?? "", style.Url) });
                    break;
                case LinkInline a:
                    Walk(a, style with { Url = a.Url }, res);
                    break;
                case EmphasisInline e:
                    Walk(e, e.DelimiterChar == '~' ? style with { Strike = true }
                        : e.DelimiterCount >= 2 ? style with { Bold = true } : style with { Italic = true }, res);
                    break;
                case ContainerInline other:
                    Walk(other, style, res);
                    break;
            }
        }
    }

    private static string AltOf(ContainerInline image)
    {
        var res = new List<MdRun>();
        Walk(image, new(""), res);
        return string.Concat(res.Select(r => r.Text));
    }
}
