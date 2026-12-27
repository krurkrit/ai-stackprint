// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Taking a member or element out of a JSON file's text keeps the rest as it was written.</summary>
public sealed class JsonTextEditRemoveTests
{
    [Theory]
    [InlineData("[1, 2, 3]", 0, "[2, 3]")]
    [InlineData("[1, 2, 3]", 1, "[1, 3]")]
    [InlineData("[1, 2, 3]", 2, "[1, 2]")]
    [InlineData("[1]", 0, "[]")]
    [InlineData("{\"a\": 1, \"b\": {\"c\": 2}}", 1, "{\"a\": 1}")]
    [InlineData("{\n  \"a\": 1,\n  \"b\": 2\n}\n", 0, "{\n  \"b\": 2\n}\n")]
    [InlineData("{\n  \"a\": 1,\n  \"b\": 2\n}\n", 1, "{\n  \"a\": 1\n}\n")]
    [InlineData("{\r\n\t\"a\": 1,\r\n\t\"b\": 2,\r\n}", 1, "{\r\n\t\"a\": 1,\r\n}")]
    [InlineData("[\n  1, // one, first\n  2 // two\n]", 0, "[\n  // one, first\n  2 // two\n]")]
    [InlineData("[\n  1, // one, first\n  2\n]", 1, "[\n  1 // one, first\n]")]
    [InlineData("[\n  1 /* , */,\n  /* two */\n  2\n]", 1, "[\n  1 /* , */\n  /* two */\n]")]
    [InlineData("[{\n  \"a\": 1\n}, {\n  \"b\": 2\n}]", 0, "[{\n  \"b\": 2\n}]")]
    [InlineData("[{\n  \"a\": 1\n}, {\n  \"b\": 2\n}]", 1, "[{\n  \"a\": 1\n}]")]
    [InlineData("[\"日本, é\", \"x\"]", 1, "[\"日本, é\"]")]
    public void One_goes_with_its_comma(string json, int at, string expected)
    {
        Assert.Equal(expected, JsonTextEdit.Remove(json, [at]).Text);
        Assert.Null(ConfigEditor.Validate("a.json", expected));
    }

    [Fact]
    public void The_lines_it_touched_are_known()
    {
        const string json = "{\n  \"a\": [\n    1,\n    2\n  ]\n}";
        Assert.Equal(new JsonTextEdit.Removal("{\n  \"a\": [\n    2\n  ]\n}", 2, 2), JsonTextEdit.Remove(json, [0, 0]));
        Assert.Equal(new JsonTextEdit.Removal("{\n  \"a\": [\n    1\n  ]\n}", 2, 3), JsonTextEdit.Remove(json, [0, 1]));   // the line before loses its comma
    }
}
