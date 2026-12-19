// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Services;
using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Setting one key in a JSON file's text keeps the rest as it was written.</summary>
public sealed class JsonTextEditTests
{
    private const string Key = "cleanupPeriodDays";

    private static string Set(string json) => JsonTextEdit.SetTopLevel(json, Key, "90");

    [Theory]
    [InlineData("{}", "{\n  \"cleanupPeriodDays\": 90\n}")]
    [InlineData("{ }", "{\n  \"cleanupPeriodDays\": 90\n}")]
    [InlineData("{\r\n}", "{\r\n  \"cleanupPeriodDays\": 90\r\n}")]
    public void An_empty_object_gets_the_key_on_a_line_of_its_own(string json, string expected) => Assert.Equal(expected, Set(json));

    [Theory]
    [InlineData("{\n    \"a\": 1\n}\n", "{\n    \"cleanupPeriodDays\": 90,\n    \"a\": 1\n}\n")]            // four spaces, as the file has
    [InlineData("{\n\t\"a\": 1,\n}", "{\n\t\"cleanupPeriodDays\": 90,\n\t\"a\": 1,\n}")]                  // tabs, and a trailing comma that stays
    [InlineData("{\r\n  \"a\": 1\r\n}", "{\r\n  \"cleanupPeriodDays\": 90,\r\n  \"a\": 1\r\n}")]          // the file's CRLF
    [InlineData("{\"a\": 1}", "{\"cleanupPeriodDays\": 90, \"a\": 1}")]                                  // one line stays one line
    [InlineData("{ \"a\": {\"cleanupPeriodDays\": 1} }", "{ \"cleanupPeriodDays\": 90, \"a\": {\"cleanupPeriodDays\": 1} }")]   // a nested key of the same name is not the one
    public void A_missing_key_is_added_as_the_first_member_in_the_file_s_own_style(string json, string expected) => Assert.Equal(expected, Set(json));

    [Theory]
    [InlineData("{\"cleanupPeriodDays\": 14}", "{\"cleanupPeriodDays\": 90}")]
    [InlineData("{\"cleanupPeriodDays\": \"14\", \"b\": true}", "{\"cleanupPeriodDays\": 90, \"b\": true}")]
    [InlineData("{\"cleanupPeriodDays\": {\"x\": [1, 2]}}", "{\"cleanupPeriodDays\": 90}")]
    [InlineData("{\"cleanupPeriodDays\": 7, \"cleanupPeriodDays\": 14}", "{\"cleanupPeriodDays\": 7, \"cleanupPeriodDays\": 90}")]   // the last one is what parsers keep
    [InlineData("{\"x\": {\"cleanupPeriodDays\": 1}, \"cleanupPeriodDays\": 14}", "{\"x\": {\"cleanupPeriodDays\": 1}, \"cleanupPeriodDays\": 90}")]
    [InlineData("{\"name\": \"Zürich – naïve 日本\", \"cleanupPeriodDays\": 14}", "{\"name\": \"Zürich – naïve 日本\", \"cleanupPeriodDays\": 90}")]   // byte offsets past non-ASCII text
    public void Where_the_key_is_only_its_value_changes(string json, string expected) => Assert.Equal(expected, Set(json));

    [Fact]
    public void Comments_and_every_other_key_stay_as_they_were()
    {
        const string json = "{ // my settings\n  \"$schema\": \"https://json.schemastore.org/claude-code-settings.json\",\n  /* allow */ \"permissions\": { \"allow\": [\"Bash(ls)\"] },\n  \"model\": \"opus\",\n}\n";
        var edited = Set(json);
        Assert.Contains("// my settings", edited, StringComparison.Ordinal);
        Assert.Contains("/* allow */", edited, StringComparison.Ordinal);
        Assert.EndsWith("  \"model\": \"opus\",\n}\n", edited, StringComparison.Ordinal);

        var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        using var before = JsonDocument.Parse(json, options);
        using var after = JsonDocument.Parse(edited, options);
        Assert.Equal(90, after.RootElement.GetProperty(Key).GetInt32());
        foreach (var p in before.RootElement.EnumerateObject())
        {
            Assert.Equal(p.Value.GetRawText(), after.RootElement.GetProperty(p.Name).GetRawText());
        }

        Assert.Equal(before.RootElement.EnumerateObject().Count() + 1, after.RootElement.EnumerateObject().Count());
    }

    [Fact]
    public void Text_that_is_not_a_JSON_object_is_refused()
    {
        Assert.Throws<InvalidOperationException>(() => Set("[1, 2]"));
        Assert.Throws<InvalidOperationException>(() => Set("30"));
        Assert.ThrowsAny<JsonException>(() => Set("{\"a\": "));
    }
}
