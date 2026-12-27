// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class LanguageFileTests
{
    private static string File(string strings = "", string locale = "th", string version = "1", string more = "") =>
        $$"""{ "version": {{version}}, "locale": "{{locale}}", "name": "ภาษาไทย", "englishName": "Thai", {{more}} "strings": { {{strings}} } }""";

    [Fact]
    public void A_good_file_is_read()
    {
        var (file, error) = LanguageFile.Read(File("""
            "a": "หนึ่ง\u200bสอง\nสาม", "b": { "other": "{count} วัน" }
            """, more: "\"authors\": [\"AI Stackprint contributors\"],"));
        Assert.Null(error);
        Assert.Equal(("th", "ภาษาไทย", "Thai", LanguageFile.Contributors), (file!.Locale, file.Name, file.EnglishName, file.Authors.Single()));
        Assert.Equal(2, file.Strings.Count);
        Assert.Equal("{count} วัน", file.Strings["b"].Form("other"));
    }

    [Theory]
    [InlineData("not json", "not valid JSON")]
    [InlineData("[]", "no version")]
    [InlineData("""{ "version": 1 }""", "locale")]
    [InlineData("""{ "version": 1, "locale": "th", "name": "x", "englishName": "x" }""", "no strings")]
    [InlineData("""{ "version": 1, "locale": "th", "name": "", "englishName": "x", "strings": {} }""", "name")]
    public void A_broken_file_is_refused(string json, string why) => Refused(json, why);

    [Fact]
    public void Each_rule_for_the_whole_file_refuses_it()
    {
        Refused(File(version: "2"), "newer AI Stackprint");
        Refused(File(locale: "TH"), "not a locale");
        Refused(File(locale: "../th"), "not a locale");
        Refused(File(locale: "ar"), "does not support ar");
        Refused(File(more: "\"authors\": [\"https://a.example\"],"), "list of names");
        Refused(File("\"a\": 1"), "a is not a text");
        Refused(File("\"a\": { \"one\": \"x\" }"), "a is not a text");
        Refused(File("\"a\": \"x\", \"a\": \"y\""), "a is there twice");
        Refused(File("\"a\": \"x\\u202Ey\""), "hidden direction");
        Refused(File("\"a\": \"x\\u0007\""), "control");
        Refused(File("\"a\": \"" + new string('x', LanguageFile.MaxBytes) + "\""), "larger than 1 MB");
    }

    private static void Refused(string json, string why)
    {
        var (file, error) = LanguageFile.Read(json);
        Assert.Null(file);
        Assert.Contains(why, error!.English, StringComparison.Ordinal);
    }
}
