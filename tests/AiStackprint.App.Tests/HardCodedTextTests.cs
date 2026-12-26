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
    private static readonly string[] _moved =
    [
        "AppActions.cs", "AppCategories.cs", "Busy.cs", "Cols.cs", "DayBars.cs", "Dialogs.cs", "Dialogs.Chrome.cs",
        "FilterBar.cs", "FilterBar.Group.cs", "FilterMenu.cs", "HeaderHelp.cs", "HealthView.cs", "HealthView.Fix.cs", "HooksView.cs", "HistoryView.cs", "HistoryView.Rows.cs", "HistoryDetails.cs", "ChangeRestore.cs", "ItemBrowser.cs", "ItemBrowser.Panel.cs", "ItemBrowser.Updates.cs", "ItemDetail.cs", "ItemDetail.Files.cs", "ItemDetail.Pin.cs", "ItemDetail.Sections.cs", "ItemDetail.Tree.cs", "ItemDetail.Updates.cs", "ItemNames.cs", "LibraryView.cs", "McpView.cs", "Levels.cs", "PermissionsView.cs", "PermissionsView.Keys.cs", "Dialogs.HookEvents.cs", "PreviewList.cs",
        "ProjectField.cs", "ProjectsView.cs", "SearchHelp.cs", "SkillFilter.cs", "SourceCell.cs", "T.cs", "Table.cs",
        "Table.Build.cs", "TagUi.cs", "TimeText.cs", "Toast.cs", "UpdateView.Plugins.cs", "UpdateView.Skills.cs", "UpdateView.ToolSkills.cs", "Widgets.Cards.cs", "Widgets.Choices.cs",
        "Widgets.Filters.cs", "Widgets.cs", "Widgets.Hover.cs", "Widgets.Inputs.cs", "Widgets.Keys.cs", "Widgets.Stepper.cs"
    ];

    /// <summary>Values that look like text but are data (a level's name in the scan, a style class); per file, since the same word can be a text in another.</summary>
    private static readonly HashSet<(string File, string Value)> _data =
    [
        ("Levels.cs", "System"), ("Levels.cs", "Local"), ("Levels.cs", "Project"), ("Levels.cs", "User"),   // the values in the scan
        ("SearchHelp.cs", "git review"), ("SearchHelp.cs", "\\\"code review\\\""), ("SearchHelp.cs", "has:mcp keyword:git"),   // what is typed in the search
        ("HealthView.cs", "Skills"), ("HealthView.cs", "Plugins"), ("HealthView.cs", "Projects"), ("HealthView.cs", "Safety"), ("HealthView.cs", "Config files"), ("HealthView.cs", "Models"),   // HealthIssue.Area
        ("AppActions.cs", "Apps"), ("AppActions.cs", "User"), ("AppActions.cs", "Project"), ("AppActions.cs", "Copied from "), ("AppActions.cs", "Moved to the backups folder"),   // a route, levels, and what History records
        ("ItemBrowser.cs", "Plugin"), ("ItemBrowser.cs", "Skill"), ("ItemBrowser.cs", "Command"), ("ItemBrowser.Panel.cs", "Plugin"), ("ItemBrowser.Panel.cs", "Skill"), ("ItemBrowser.Panel.cs", "Command"),   // Item.Kind
        ("ItemBrowser.Updates.cs", "Plugin"), ("ItemBrowser.Updates.cs", "Skill"), ("ItemBrowser.Updates.cs", "Not checked"), ("ItemDetail.cs", "Plugin"), ("ItemDetail.cs", "Skill"), ("ItemDetail.Sections.cs", "Skill"), ("ItemDetail.Updates.cs", "Skill"),
        ("LibraryView.cs", "Plugin"), ("LibraryView.cs", "Skill"), ("LibraryView.cs", "Command"), ("SkillFilter.cs", "Skill"), ("SkillFilter.cs", "Agent only"), ("SkillFilter.cs", "User only"), ("SkillFilter.cs", "Agent and User"), ("ItemNames.cs", "Agent only"), ("ItemNames.cs", "User only"), ("ItemNames.cs", "Agent and User"), ("ItemNames.cs", "Bundled"), ("ItemNames.cs", "Folder"),
        ("UpdateView.Plugins.cs", "Skill"), ("UpdateView.Skills.cs", "git pull --ff-only"), ("UpdateView.ToolSkills.cs", "skills update"), ("UpdateView.Skills.cs", " did not run"), ("UpdateView.Skills.cs", "{did} failed (exit {code})"), ("UpdateView.Skills.cs", "{did}: not changed"),   // what History records
        ("SourceCell.cs", "Plugin"), ("PermissionsView.Keys.cs", "Rules"), ("PermissionsView.Keys.cs", "Keys"),
        ("PermissionsView.cs", "Mode"), ("PermissionsView.cs", "Allow"), ("PermissionsView.cs", "Ask"), ("PermissionsView.cs", "Deny"), ("PermissionsView.cs", "Sandbox"), ("PermissionsView.cs", "Hook"), ("PermissionsView.cs", "Health"),
        ("McpView.cs", "Warning"), ("HooksView.cs", "Warning"), ("Widgets.Filters.cs", "Pressed")
    ];

    [Fact]
    public void Moved_views_have_no_text_of_their_own()
    {
        var bad = new List<string>();
        foreach (var name in _moved)
        {
            var lines = File.ReadAllLines(Path.Combine(Root(), "src", "App", "Ui", name));
            bad.AddRange(lines.SelectMany((l, i) => Literals(l).Where(IsText).Where(s => !_data.Contains((name, s))).Select(s => $"{name}:{i + 1}: \"{s}\"")));
        }

        Assert.True(bad.Count == 0, "Text in the code; give it an id in default/strings.json and use T.Get:\n" + string.Join("\n", bad));
    }

    [Fact]
    public void Every_id_in_the_code_exists_and_every_text_is_used()
    {
        var code = Directory.GetFiles(Path.Combine(Root(), "src", "App", "Ui"), "*.cs").SelectMany(File.ReadAllLines).ToList();
        var unknown = code.SelectMany(l => Ids().Matches(Uncommented(l)).Select(m => m.Groups[1].Value)).Where(id => !EnglishTexts.All.ContainsKey(id)).Distinct();
        Assert.Empty(unknown);
        // An id handed on (a filter's label, a choice between two ids) is a literal too: one of a known section must exist
        var sections = EnglishTexts.All.Keys.Select(id => id.Split('.')[0]).ToHashSet(StringComparer.Ordinal);
        Assert.Empty(code.SelectMany(Literals).Where(l => IdForm().IsMatch(l) && sections.Contains(l.Split('.')[0]) && !EnglishTexts.All.ContainsKey(l)).Distinct());
        var literals = code.SelectMany(Literals).ToHashSet(StringComparer.Ordinal);
        Assert.All(EnglishTexts.All.Keys, id => Assert.Contains(id, literals));
    }

    [Theory]
    [InlineData("Txt(\"No git\")", true)]
    [InlineData("Txt(\"no git here\")", true)]
    [InlineData("Txt(\"Checking…\")", true)]
    [InlineData("$\"{(int)ago.TotalHours} h ago\"", true)]
    [InlineData("\"Yesterday \" + time", true)]
    [InlineData("\"Open \" + name", true)]
    [InlineData("$\"{f.Where} · line {f.Line}\"", true)]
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

    [GeneratedRegex(@"\p{L}{2,}[,.;:]?\s+\p{L}{2,}|^\p{Lu}\p{Ll}+[….?!]?$|^\p{Lu}\p{Ll}+:?\s+$|\}\s*\p{L}{2,}|\}[\s·,(]+\p{L}+\s|\p{L}{2,}:?\s+\{")]
    private static partial Regex Text();

    [GeneratedRegex("\"((?:[^\"\\\\]|\\\\.)*)\"")]
    private static partial Regex Strings();

    [GeneratedRegex(@"^\s*//.*|\s//\s.*")]
    private static partial Regex Comment();

    [GeneratedRegex(@"^[a-z]\w*(\.\w+)+$")]
    private static partial Regex IdForm();

    [GeneratedRegex("\\bT\\.Get\\(\"([^\"]+)\"")]
    private static partial Regex Ids();
}
