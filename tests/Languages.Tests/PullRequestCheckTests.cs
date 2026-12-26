// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;

using AiStackprint.Languages;
using AiStackprint.Services;

using Xunit;

namespace Languages.Tests;

/// <summary>One bad pull request per rule, and good ones.</summary>
public class PullRequestCheckTests
{
    private const string Path = "languages/th.json";

    internal static byte[] Thai(params (string Id, string Text)[] texts) => File("th", texts);

    internal static byte[] File(string locale, params (string Id, string Text)[] texts) =>
        Encoding.UTF8.GetBytes(new LanguageFile(locale, "ภาษาไทย", "Thai", ["Somchai"], texts.ToDictionary(t => t.Id, t => new LanguageText(t.Text))).ToJson());

    private static ChangedFile Added(byte[] now, string path = Path) => new('A', path, "100644", now.Length, null, now);

    private static CheckResult Run(params ChangedFile[] files) => PullRequestCheck.Run(files, "somchai");

    [Fact]
    public void A_good_file_passes()
    {
        var r = Run(Added(Thai(("projects.title", "โปรเจกต์"), ("common.days", "{count} วัน"))));
        Assert.Equal((0, 0), (r.ErrorCount, r.WarningCount));   // the author is found whatever the case of the name
        var f = Assert.Single(r.Files);
        Assert.Equal((2, 2, EnglishTexts.All.Count - 2), (f.Usable, f.Changes.Count, f.Missing.Count));
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData("languages/README.md")]
    [InlineData("languages/index.json")]
    [InlineData("languages/en.json")]
    [InlineData("languages/more/th.json")]
    [InlineData("languages/thai.json")]
    [InlineData("languages/th.Formal.json")]
    [InlineData("languages/th.json\n")]
    [InlineData(".github/workflows/language-check.yml")]
    public void Another_file_is_an_error(string path) => Assert.Single(Run(Added(Thai(), path), Added(Thai())).Errors);

    [Theory]
    [InlineData('D', "000000", 0)]
    [InlineData('A', "120000", 10)]
    [InlineData('M', "100755", 10)]
    [InlineData('A', "100644", LanguageFile.MaxBytes + 1)]
    public void A_deleted_file_a_link_a_program_and_a_large_file_are_errors(char status, string mode, long size) =>
        Assert.Single(Run(new ChangedFile(status, Path, mode, size, null, null)).Errors);

    [Fact]
    public void A_file_that_cannot_be_read_is_an_error()
    {
        Assert.Equal("The file is not UTF-8.", Error([0x7B, 0xFF, 0x7D]));
        Assert.StartsWith("The file starts with a byte order mark", Error([0xEF, 0xBB, 0xBF, .. Thai()]), StringComparison.Ordinal);
        Assert.StartsWith("The file is not valid JSON", Error("{"u8.ToArray()), StringComparison.Ordinal);
        Assert.Equal("The file says locale \"fr\", its name says \"th\".", Error(File("fr")));
        Assert.Equal("projects.title has control or hidden direction characters.", Error(Thai(("projects.title", "a\u202Eb"))));
        static string Error(byte[] now) => Assert.Single(Assert.Single(Run(Added(now)).Files).Errors);
    }

    [Fact]
    public void A_text_that_does_not_fit_is_an_error_only_when_it_is_changed_here()
    {
        var old = Thai(("common.days", "วัน"), ("gone.from.the.app", "x"));
        var r = Run(new ChangedFile('M', Path, "100644", 1, old, Thai(("common.days", "วัน"), ("gone.from.the.app", "x"), ("projects.title", "โปรเจกต์"))));
        Assert.Equal((0, 2), (r.ErrorCount, r.WarningCount));

        r = Run(new ChangedFile('M', Path, "100644", 1, old, Thai(("common.days", "วัน ๆ"), ("no.such.text", "x"))));
        Assert.Equal(["common.days: {count} is missing.", "no.such.text: The app has no text with this id."], r.Files[0].Errors);
        Assert.Contains(r.Files[0].Changes, c => c is { Id: "gone.from.the.app", Now: null });
    }

    [Fact]
    public void What_an_older_app_or_another_name_loses_is_a_warning()
    {
        var before = new LanguageFile("th", "ภาษาไทย", "Thai", ["Somchai", "Malee"], new Dictionary<string, LanguageText> { ["projects.title"] = new("โปรเจกต์"), ["logs.title"] = new("ล็อก"), ["gone.from.the.app"] = new("x") });
        var now = before with { Name = "ภาษาไทย 2", Authors = ["Somchai"], Strings = new Dictionary<string, LanguageText> { ["logs.title"] = new("ล็อก") } };
        var r = Run(new ChangedFile('M', Path, "100644", 1, Encoding.UTF8.GetBytes(before.ToJson()), Encoding.UTF8.GetBytes(now.ToJson())));
        Assert.Equal(0, r.ErrorCount);
        Assert.Equal(["Takes away 1 translated texts the app still has (exported from an older version?): projects.title", "The language is named ภาษาไทย 2 · Thai, before ภาษาไทย · Thai.", "No longer in authors: Malee"], r.Files[0].Warnings);

        var added = Run(Added(Encoding.UTF8.GetBytes((now with { Name = "Mine" }).ToJson())));
        Assert.Equal("The language is named Mine · Thai, usually ภาษาไทย · Thai.", Assert.Single(added.Files[0].Warnings));
    }

    [Fact]
    public void Things_to_look_at_are_warnings()
    {
        var r = PullRequestCheck.Run([Added(Thai(("projects.title", "Projects"), ("dashboard.title", new string('ก', 40)), ("logs.title", new string('ก', 30) + "\u200B" + new string('ก', 30))))], "other-person");
        Assert.Equal(0, r.ErrorCount);
        Assert.Collection(r.Files[0].Warnings,
            w => Assert.StartsWith("other-person is not in", w, StringComparison.Ordinal),
            w => Assert.EndsWith(": projects.title", w, StringComparison.Ordinal),
            w => Assert.EndsWith(": dashboard.title", w, StringComparison.Ordinal));
        Assert.DoesNotContain(PullRequestCheck.Run([Added(File("en-GB", ("projects.title", "Projects")), "languages/en-GB.json")], "Somchai").Files[0].Warnings, w => w.StartsWith("Same as the English", StringComparison.Ordinal));
    }
}
