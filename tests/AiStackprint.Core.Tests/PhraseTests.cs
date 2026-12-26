// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public class PhraseTests
{
    private static Phrase Links(int count) => Phrase.Of("finding.project.links", ("file", "AGENTS.md"), ("count", count), ("links", Phrase.List(Enumerable.Range(1, count).Select(n => $"{n}.md"), 5)));

    [Fact]
    public void A_phrase_reads_as_its_text_with_its_values_and_plural()
    {
        Assert.Equal("AGENTS.md links to 1 file that does not exist: 1.md.", Links(1).English);
        Assert.Equal("AGENTS.md links to 7 files that do not exist: 1.md, 2.md, 3.md, 4.md, 5.md and 2 more.", Links(7).English);
    }

    [Fact]
    public void Two_phrases_that_say_the_same_are_equal()
    {
        Assert.Equal(Links(7), Links(7));
        Assert.Equal(Links(7).GetHashCode(), Links(7).GetHashCode());
        Assert.NotEqual(Links(7), Links(6));
        Assert.Single(new HashSet<Finding> { new(Links(2)), new(Links(2)) });
    }

    [Fact]
    public void A_phrase_comes_back_from_a_file_as_it_was()
    {
        foreach (var p in new[] { Links(1), Links(7), Phrase.Raw("Access denied"), Phrase.Sentences(Links(2), null, Phrase.Raw("x")) })
        {
            var back = JsonSerializer.Deserialize<Phrase>(JsonSerializer.Serialize(p))!;
            Assert.Equal(p, back);
            Assert.Equal(p.English, back.English);
        }
    }

    [Theory]
    [InlineData("\"CLAUDE.md is empty.\"")]   // as a version before phrases saved it
    [InlineData("[\"finding.not.there\"]")]
    [InlineData("[\"finding.project.links\",\"file\",\"a\"]")]   // a plural without its number
    [InlineData("[\"finding.project.empty\",\"file\",true]")]
    [InlineData("[]")]
    public void A_file_with_something_else_is_not_read(string json) => Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Phrase>(json));

    [Fact]
    public void A_phrase_is_in_the_language_that_asks_for_it_down_to_the_phrases_in_it()
    {
        var english = new Dictionary<string, EnglishText>(StringComparer.Ordinal)
        {
            ["a"] = new(new("When {app} starts: {finding}"), null, false),
            ["b"] = new(new("{file} is empty."), null, false),
        };
        var thai = new LanguageFile("th", "ไทย", "Thai", [], new Dictionary<string, LanguageText>(StringComparer.Ordinal) { ["a"] = new("เมื่อ {app} เริ่ม: {finding}"), ["b"] = new("{file} ว่าง") });
        var p = Phrase.Of("a", ("app", "Codex"), ("finding", Phrase.Of("b", ("file", "AGENTS.md"))));

        Assert.Equal("เมื่อ Codex เริ่ม: AGENTS.md ว่าง", p.In(new Texts(thai, english)));
        Assert.Equal("When Codex starts: AGENTS.md is empty.", p.In(new Texts(null, english)));
    }

    [Fact]
    public void A_date_takes_the_names_of_the_language_and_comes_back_from_a_file()
    {
        var day = LimitWords.Day(new DateTime(2026, 3, 4, 5, 6, 0, DateTimeKind.Local));
        var thai = new Texts(new LanguageFile("th", "ไทย", "Thai", [], new Dictionary<string, LanguageText> { ["date.days.short"] = new("อา, จ, อ, พ, พฤ, ศ, ส") }));
        Assert.Equal("Wed 05:06", day.English);
        Assert.Equal("พ 05:06", day.In(thai));
        Assert.Equal(day, System.Text.Json.JsonSerializer.Deserialize<Phrase>(System.Text.Json.JsonSerializer.Serialize(day)));
        Assert.Throws<System.Text.Json.JsonException>(() => System.Text.Json.JsonSerializer.Deserialize<Phrase>("""["@", "", "date.weekdayTimeOnly", "", "soon"]"""));
    }

    [Theory]
    [InlineData("\"742 models saved.\"")]   // before the texts had ids
    [InlineData("[\"gone.id\"]")]
    [InlineData("{ \"a\": [1, 2] }")]
    public void A_text_state_json_cannot_read_is_dropped_and_the_rest_stays(string old)
    {
        var state = JsonSerializer.Deserialize<UiState>($$"""{ "BenchmarkResult": {{old}}, "BenchmarkKey": "k" }""")!;
        Assert.Null(state.BenchmarkResult);
        Assert.Equal("k", state.BenchmarkKey);

        state.BenchmarkResult = Phrase.Of("benchmarks.stored", ("count", 742));
        Assert.Equal("742 models saved.", JsonSerializer.Deserialize<UiState>(JsonSerializer.Serialize(state))!.BenchmarkResult?.English);
    }
}
