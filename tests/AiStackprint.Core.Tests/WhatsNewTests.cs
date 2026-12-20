// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public class WhatsNewTests
{
    private const string Sample = """
        ## 0.8.0 (2026-12-20)

        ### New
        - Alert me on the limits card
        - Keys and sign-in
        - Providers tab
        - History page

        ### Fixed
        - A collapsed side menu keeps its scroll bar clear
        - Projects are listed A to Z

        ### Empty

        Some words outside a list are left out.
        """;

    [Fact]
    public void The_notes_are_read_as_groups_with_their_items()
    {
        var n = ReleaseNotes.Parse(Sample);
        Assert.Equal(["New", "Fixed"], n.Groups.Select(g => g.Title));   // the release title and an empty group are not groups
        Assert.Equal((4, 2, 0), (n.Count("New"), n.Count("fixed"), n.Count("Faster")));
        Assert.Equal(["Alert me on the limits card", "Keys and sign-in", "Providers tab"], n.Highlights(3));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("just a sentence, no headings")]
    public void Text_without_groups_gives_empty_notes(string? md)
    {
        var n = ReleaseNotes.Parse(md);
        Assert.True(n.IsEmpty);
        Assert.Empty(n.Highlights(3));
    }

    private static StoredNotes Notes(string v) => new() { Version = v, Markdown = Sample };

    [Fact]
    public void The_card_is_due_once_after_an_update_of_a_release_build()
    {
        Assert.True(WhatsNew.Due("0.7.4", "0.8.0", Notes("0.8.0"), null, true));
        Assert.False(WhatsNew.Due("0.7.4", "0.8.0", Notes("0.8.0"), "0.8.0", true));   // already shown for this version
        Assert.False(WhatsNew.Due("0.7.4", "0.8.0", Notes("0.8.0"), null, false));    // switched off
    }

    [Theory]
    [InlineData(null, "0.8.0")]               // first start with state: a first install, not an update
    [InlineData("0.8.0", "0.8.0")]            // same version
    [InlineData("0.8.0", "0.7.4")]            // went back (Roll back): not "what's new"
    [InlineData("0.7.4", "0.8.1-alpha.0.3")]  // a development checkout changes with every commit
    [InlineData("junk", "0.8.0")]
    public void The_card_is_not_due_when_it_was_not_an_update_of_a_release_build(string? last, string now) =>
        Assert.False(WhatsNew.Due(last, now, Notes(now), null, true));

    [Fact]
    public void The_card_needs_the_notes_of_this_version()
    {
        Assert.False(WhatsNew.Due("0.7.4", "0.8.0", null, null, true));              // updated by hand: nothing was received
        Assert.False(WhatsNew.Due("0.7.4", "0.8.0", Notes("0.7.9"), null, true));    // notes of another version
    }

    [Fact]
    public void Only_a_release_with_notes_is_kept_and_a_long_text_is_cut()
    {
        Assert.Null(WhatsNew.Keep(null));
        Assert.Null(WhatsNew.Keep(new UpdateCheck.Release(new Version(0, 8, 0), "https://github.com/krurkrit/ai-stackprint/releases/tag/v0.8.0")));
        var kept = WhatsNew.Keep(new UpdateCheck.Release(new Version(0, 8, 0), "https://github.com/krurkrit/ai-stackprint/releases/tag/v0.8.0", new string('x', 50_000)));
        Assert.Equal(("0.8.0", 20_000), (kept!.Version, kept.Markdown.Length));
    }

    [Fact]
    public void A_release_reply_carries_its_notes()
    {
        var r = UpdateCheck.Parse("""{ "tag_name": "v0.8.0", "html_url": "https://github.com/krurkrit/ai-stackprint/releases/tag/v0.8.0", "body": "### New\n- one" }""");
        Assert.Equal("### New\n- one", r!.Notes);
        Assert.Null(UpdateCheck.Parse("""{ "tag_name": "v0.8.0", "html_url": "https://github.com/krurkrit/ai-stackprint/releases/tag/v0.8.0" }""")!.Notes);
    }
}
