// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>
/// Texts on screen come from <c>default/strings.json</c> through <c>T.Get</c>. Pages move one at a time (docs/plan-languages.md, phase 3): add the file to <see cref="_moved"/>
/// when its texts are out, and it stays that way.
/// </summary>
public partial class HardCodedTextTests
{
    private static readonly string[] _moved = ["ProjectsView.cs"];

    [Fact]
    public void Moved_views_have_no_text_of_their_own()
    {
        var bad = new List<string>();
        foreach (var name in _moved)
        {
            var lines = File.ReadAllLines(Path.Combine(Root(), "src", "App", "Ui", name));
            bad.AddRange(lines.SelectMany((l, i) => Literals(l).Where(IsText).Select(s => $"{name}:{i + 1}: \"{s}\"")));
        }

        Assert.True(bad.Count == 0, "Text in the code; give it an id in default/strings.json and use T.Get:\n" + string.Join("\n", bad));
    }

    [Fact]
    public void Every_id_in_the_code_exists_and_every_text_is_used()
    {
        var code = Directory.GetFiles(Path.Combine(Root(), "src", "App", "Ui"), "*.cs").SelectMany(File.ReadAllLines).ToList();
        var unknown = code.SelectMany(l => Ids().Matches(Uncommented(l)).Select(m => m.Groups[1].Value)).Where(id => !EnglishTexts.All.ContainsKey(id)).Distinct();
        Assert.Empty(unknown);
        var literals = code.SelectMany(Literals).ToHashSet(StringComparer.Ordinal);
        Assert.All(EnglishTexts.All.Keys, id => Assert.Contains(id, literals));
    }

    [Theory]
    [InlineData("Txt(\"No git\")", true)]
    [InlineData("Txt(\"no git here\")", true)]
    [InlineData("Txt(\"Checking…\")", true)]
    [InlineData("Txt($\"{n} warnings\")", true)]
    [InlineData("T.Get(\"projects.title\")", false)]
    [InlineData("x.Go(\"Project:\" + path)", false)]
    [InlineData("n.ToString(\"N0\")", false)]
    [InlineData("var a = 1;   // \"Some words here\"", false)]
    public void Text_is_told_from_names_and_formats(string line, bool text) => Assert.Equal(text, Literals(line).Any(IsText));

    private static IEnumerable<string> Literals(string line) => Strings().Matches(Uncommented(line)).Select(m => m.Groups[1].Value);

    private static string Uncommented(string line) => Comment().Replace(line, "");

    /// <summary>Two words, a capitalized word, or a word after a value; not ids, icon names, routes or formats.</summary>
    private static bool IsText(string s) => Text().IsMatch(s);

    private static string Root([System.Runtime.CompilerServices.CallerFilePath] string here = "")
    {
        var d = new DirectoryInfo(Path.GetDirectoryName(here)!);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "AiStackprint.slnx")))
        {
            d = d.Parent;
        }

        return d?.FullName ?? throw new DirectoryNotFoundException("AiStackprint.slnx not found above the test folder");
    }

    [GeneratedRegex(@"\p{L}{2,}[,.;]?\s+\p{L}{2,}|^\p{Lu}\p{Ll}+[….?!]?$|\}\s*\p{L}{2,}")]
    private static partial Regex Text();

    [GeneratedRegex("\"((?:[^\"\\\\]|\\\\.)*)\"")]
    private static partial Regex Strings();

    [GeneratedRegex(@"^\s*//.*|\s//\s.*")]
    private static partial Regex Comment();

    [GeneratedRegex("\\bT\\.Get\\(\"([^\"]+)\"")]
    private static partial Regex Ids();
}
