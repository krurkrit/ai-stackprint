// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class MarkdownPreviewTests
{
    private static IEnumerable<MdRun> Runs(string md) => All(MarkdownPreview.Parse(md)).SelectMany(n => n.Runs);

    private static IEnumerable<MdNode> All(IEnumerable<MdNode> nodes) => nodes.SelectMany(n => new[] { n }.Concat(All(n.Children)));

    [Theory]
    [InlineData("**[x](https://a.org)**")]
    [InlineData("[**x**](https://a.org \"title\")")]
    [InlineData("**[x][r]**\n\n[r]: https://a.org")]
    public void A_bold_link_is_both(string md)
    {
        var run = Assert.Single(Runs(md));

        Assert.Equal(("x", true, "https://a.org"), (run.Text, run.Bold, run.Url));
    }

    [Fact]
    public void Bare_addresses_and_strikethrough_are_read()
    {
        var runs = Runs("See https://a.org. ~~old~~ List<string>").ToList();

        Assert.Equal("https://a.org", Assert.Single(runs, r => r.Url != null).Url);
        Assert.Equal("old", Assert.Single(runs, r => r.Strike).Text);
        Assert.Contains("List<string>", string.Concat(runs.Select(r => r.Text)));
    }

    [Fact]
    public void Single_lines_join_and_blocks_are_read_as_VS_Code_does()
    {
        var doc = MarkdownPreview.Parse("Title\n---\n\n* * *\n\none\ntwo\n\n- [x] done\n  more\n\n> - quoted\n\n- item\n\n  ```sh\n  ls\n  ```");

        Assert.Equal((MdNodeKind.Heading, 2, "title"), (doc[0].Kind, doc[0].Level, doc[0].Info));
        Assert.Equal(MdNodeKind.Rule, doc[1].Kind);
        Assert.Equal("one two", string.Concat(doc[2].Runs.Select(r => r.Text)));
        var item = doc[3].Children[0];
        Assert.True(item.Done);
        Assert.Equal("done more", string.Concat(item.Children[0].Runs.Select(r => r.Text)).Trim());
        Assert.Equal(MdNodeKind.List, doc[4].Children[0].Kind);
        Assert.Contains(All(doc), n => n.Kind == MdNodeKind.Code && n.Info == "sh" && n.Code == "ls");
    }

    [Fact]
    public void Html_blocks_keep_their_images_links_and_line_breaks_however_indented()
    {
        var doc = MarkdownPreview.Parse("""
            <p align="center">
                <a href="https://x.org"><img alt="Logo" width="120" src="art/my logo.png"></a><br>
                <a href="#use">Use</a>
            </p>
            """);

        Assert.DoesNotContain(All(doc), n => n.Kind == MdNodeKind.Code);
        var runs = All(doc).SelectMany(n => n.Runs).ToList();
        Assert.Equal(new MdImage("Logo", "art/my%20logo.png#w=120", "https://x.org"), runs.Single(r => r.Image != null).Image);
        Assert.Contains(runs, r => r.Text == "\n");
        Assert.Contains(runs, r => r.Url == "#use");
    }

    [Fact]
    public void A_heading_and_a_table_cell_keep_their_images()
    {
        var doc = MarkdownPreview.Parse("# ![logo](a.png) Name\n\n| a |\n|---|\n| [![b](b.svg)](https://b.org) |");

        Assert.Equal("a.png", doc[0].Runs.Single(r => r.Image != null).Image!.Source);
        Assert.Equal("https://b.org", All(doc).SelectMany(n => n.Runs).Last(r => r.Image != null).Image!.Link);
    }
}
