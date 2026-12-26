// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Languages;
using AiStackprint.Services;

using Xunit;

namespace Languages.Tests;

public class LanguageIndexTests
{
    [Fact]
    public void The_list_says_what_each_file_is_and_leaves_out_a_broken_one()
    {
        var thai = PullRequestCheckTests.Thai(("projects.title", "โปรเจกต์"), ("no.such.text", "x"));
        var (json, left) = LanguageIndex.Build([new("languages/th.json", thai, "abc", "2026-12-26"), new("languages/fr.json", [1], "abc", "2026-12-26")]);
        Assert.Equal("languages/fr.json", Assert.Single(left).Path);
        using var doc = JsonDocument.Parse(json);
        var l = Assert.Single(doc.RootElement.GetProperty("languages").EnumerateArray());
        Assert.Equal(("th.json", "th", "Thai", 1, thai.Length, "abc"), (l.GetProperty("file").GetString(), l.GetProperty("locale").GetString(), l.GetProperty("englishName").GetString(),
            l.GetProperty("texts").GetInt32(), l.GetProperty("size").GetInt32(), l.GetProperty("commit").GetString()));
        Assert.Matches("^[0-9a-f]{64}$", l.GetProperty("sha256").GetString());
        Assert.DoesNotContain('\r', json);
    }

    [Fact]
    public void The_raw_list_of_git_is_read_with_any_file_name()
    {
        var id = new string('0', 40);
        var all = Repository.Parse($":100644 100644 {id} {id} M\0languages/th.json\0:000000 120000 {id} {id} A\0a b\nc\0").ToList();
        Assert.Equal([('M', "languages/th.json", "100644"), ('A', "a b\nc", "120000")], all.Select(f => (f.Status, f.Path, f.Mode)));
    }

    /// <summary>A text that no longer fits the English is only a warning, so changing the English never fails here.</summary>
    [Fact]
    public void Every_language_in_the_repository_can_be_read()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "AiStackprint.slnx")))
        {
            root = Path.GetDirectoryName(root)!;
        }

        Assert.All(Directory.EnumerateFiles(Path.Combine(root, "languages"), "*.json").Where(p => Path.GetFileName(p) != "index.json"), p =>
        {
            var name = LanguagePath.Folder + Path.GetFileName(p);
            Assert.NotNull(LanguagePath.Locale(name));
            Assert.Null(LanguageReader.Read(name, File.ReadAllBytes(p)).Error);
        });
    }
}
