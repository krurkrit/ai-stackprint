// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Settings › Language in the whole window: a copy is made, edited, picked and removed, and another language shows everywhere at once.</summary>
public sealed class LanguagePageTests : IDisposable
{
    private readonly FakeHome _home = new();
    private MainWindow? _w;

    public void Dispose()
    {
        _w?.Close();
        T.Use(null);
        _home.Dispose();
    }

    private MainWindow Open(string view)
    {
        _w = new MainWindow();
        _w.Show();
        Ui.WaitUntil(() => Ui.Texts(_w).Contains("Claude Code"), 20000);
        Go(view);
        return _w;
    }

    private void Go(string view)
    {
        W.GoAction!(view);
        Settle();
    }

    private void Settle()
    {
        Dispatcher.UIThread.RunJobs();
        Ui.WaitUntil(() => !_w!.GetVisualDescendants().Any(v => v.Classes.Contains(Ui.BusyClass) && v.IsEffectivelyVisible), 20000);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Waits with the UI thread free, as in the app: a timer does not tick while a test holds the thread after a page change.</summary>
    private static async Task Shown(Func<bool> done)
    {
        for (var i = 0; i < 100 && !done(); i++)
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        Assert.True(done(), "Timed out waiting for the UI");
    }

    private RadioButton Pick(string name) => _w!.GetVisualDescendants().OfType<RadioButton>().First(r => Avalonia.Automation.AutomationProperties.GetName(r) == name);

    private TextBox Box(string id, string form = "other") => _w!.GetVisualDescendants().OfType<TextBox>().First(r => Avalonia.Automation.AutomationProperties.GetName(r) == $"{id} {form}");

    private void Search(string text)
    {
        _w!.GetVisualDescendants().OfType<TextBox>().First(b => b.PlaceholderText == "Search texts").Text = text;
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void A_copy_is_edited_and_shows_at_once_when_picked()
    {
        var own = OwnLanguages.Mine.Copy(EnglishTexts.File, "My Eng");
        var w = Open(LanguageSection.Page);
        Assert.True(Pick("English").IsChecked);
        Assert.Contains("Copied from English, 0 texts changed", Ui.Texts(w));

        Ui.Click(Ui.Button(w, "Edit"));
        Settle();
        Search("projects.title");
        Box("projects.title").Text = "My projects";
        Search("");
        Go(LanguageSection.Page);   // leaving saves, without waiting
        Assert.Equal("My projects", OwnLanguages.Mine.Find(own.Id)!.Text("projects.title")!.Form("other"));
        Assert.Contains("Copied from English, 1 text changed", Ui.Texts(w));
        Go("Projects");
        Assert.DoesNotContain("My projects", Ui.Texts(w));   // not picked yet

        Go(LanguageSection.Page);
        Pick("My Eng").IsChecked = true;
        Settle();
        Assert.Equal("yours/my-eng", SettingsStore.Load().Language);
        Assert.True(Pick("My Eng").IsChecked);   // on the page built again
        Assert.False(Pick("English").IsChecked);
        Go("Projects");
        Assert.Contains("My projects", Ui.Texts(w));

        Go(LanguageSection.Page);
        Pick("English").IsChecked = true;
        Settle();
        Go("Projects");
        Assert.DoesNotContain("My projects", Ui.Texts(w));
    }

    [AvaloniaFact]
    public async Task Typing_in_the_language_on_screen_changes_the_title_bar_and_keeps_the_box()
    {
        OwnLanguages.Mine.Copy(EnglishTexts.File, "My Eng");
        var w = Open(LanguageSection.Page);
        Pick("My Eng").IsChecked = true;
        Settle();
        Go(LanguageSection.Page + ":my-eng");
        Search("window.search");
        var box = Box("window.search");
        box.Focus();
        box.Text = "Find it";
        await Shown(() => Ui.Texts(w).Contains("Find it"));   // saved a moment after the last key
        Assert.True(box.IsFocused);
        Assert.Same(box, Box("window.search"));
        Assert.Contains("Changed 1", Ui.ButtonTexts(w));
    }

    [AvaloniaFact]
    public void The_editor_filters_marks_what_cannot_be_used_and_puts_a_text_back()
    {
        var own = OwnLanguages.Mine.Copy(EnglishTexts.File, "My Eng");
        var w = Open(LanguageSection.Page + ":my-eng");
        Search("language.remove.title");
        Assert.Contains("Safety", Ui.Texts(w));
        Box("language.remove.title").Text = "Go?";
        Assert.Contains("{name} is missing. The English text shows.", Ui.Texts(w));

        Search("common.days");
        Assert.Contains("For one", Ui.Texts(w));
        Box("common.days", "one").Text = "a day";
        Search("");
        Ui.Click(Ui.Button(w, "Changed 2"));
        Dispatcher.UIThread.RunJobs();
        Assert.Contains("common.days", Ui.Texts(w));
        Assert.DoesNotContain("projects.title", Ui.Texts(w));

        Search("common.days");
        Ui.Click(w.GetVisualDescendants().OfType<Button>().First(b => b.IsVisible && ToolTip.GetTip(b) as string == "Put this text back as it was"));
        Assert.Equal("{count} day", Box("common.days", "one").Text);
        Assert.Contains("Changed 1", Ui.ButtonTexts(w));
        Go("Projects");
        Assert.Equal(1, OwnLanguages.Mine.Find(own.Id)!.ChangedCount);
    }

    [AvaloniaFact]
    public async Task A_file_changed_elsewhere_is_not_written_over_and_can_be_read_again()
    {
        var own = OwnLanguages.Mine.Copy(EnglishTexts.File, "My Eng");
        var w = Open(LanguageSection.Page + ":my-eng");
        Search("projects.title");
        File.WriteAllText(own.Path, File.ReadAllText(own.Path).Replace("\"projects.title\": \"Projects\"", "\"projects.title\": \"From outside\"", StringComparison.Ordinal));
        Box("projects.title").Text = "typed";
        await Shown(() => Ui.ButtonTexts(w).Contains("Read the file again"));
        Ui.Click(Ui.Button(w, "Read the file again"));
        Settle();
        Search("projects.title");
        Assert.Equal("From outside", Box("projects.title").Text);
    }

    [AvaloniaFact]
    public void What_was_just_typed_is_saved_when_the_window_closes()
    {
        OwnLanguages.Mine.Copy(EnglishTexts.File, "My Eng");
        var w = Open(LanguageSection.Page + ":my-eng");
        Search("projects.title");
        Box("projects.title").Text = "typed";
        w.Close();
        _w = null;
        Assert.Equal("typed", OwnLanguages.Mine.Find("my-eng")!.Text("projects.title")!.Form("other"));
    }

    [AvaloniaFact]
    public void The_window_closes_while_the_language_on_screen_is_typed()
    {
        OwnLanguages.Mine.Copy(EnglishTexts.File, "My Eng");
        var w = Open(LanguageSection.Page);
        Pick("My Eng").IsChecked = true;
        Settle();
        Go(LanguageSection.Page + ":my-eng");
        Search("window.search");
        Box("window.search").Text = "typed";
        w.CloseByUser();
        Dispatcher.UIThread.RunJobs();
        Assert.False(w.IsVisible);
        _w = null;
        Assert.Equal("typed", OwnLanguages.Mine.Find("my-eng")!.Text("window.search")!.Form("other"));
    }

    [AvaloniaFact]
    public void An_emptied_plural_form_is_saved_and_marked()
    {
        OwnLanguages.Mine.Copy(EnglishTexts.File, "My Eng");
        var w = Open(LanguageSection.Page + ":my-eng");
        Search("common.days");
        Box("common.days").Text = "";
        Assert.Contains("The text is empty. The English text shows.", Ui.Texts(w));
        Go(LanguageSection.Page);
        var back = OwnLanguages.Mine.Find("my-eng")!;
        Assert.Equal(("{count} day", ""), (back.Text("common.days")!.Form("one"), back.Text("common.days")!.Form("other")));
        Assert.Equal("2 days", new Texts(back.File).Get("common.days", ("count", 2)));
    }

    [AvaloniaFact]
    public void Search_opens_in_the_new_language()
    {
        OwnLanguages.Mine.Add(OtherLanguageTests.Language());
        var w = Open(LanguageSection.Page);
        Pick("Test").IsChecked = true;
        Settle();
        Ui.Click(w.GetVisualDescendants().OfType<Button>().First(b => Ui.Texts(b).Contains(OtherLanguageTests.Marked("Search · Ctrl+K"))));
        Dispatcher.UIThread.RunJobs();
        Assert.Contains(w.GetVisualDescendants().OfType<TextBox>(), b => b.PlaceholderText == T.Get("palette.hint"));
        Assert.Contains(OtherLanguageTests.Marked("Dashboard"), Ui.Texts(w));
    }

    [AvaloniaFact]
    public void Save_a_copy_starts_a_translation_or_keeps_english()
    {
        var w = Open(LanguageSection.Page);
        var (d, name, into) = Dialog();
        Assert.Equal("My English", name.Text);
        into.SelectedIndex = LanguageLocale.All.Select(l => l.Locale).ToList().IndexOf("th") + 1;
        Assert.Equal("ภาษาไทย", name.Text);
        Assert.Contains("Starts empty, to translate into Thai. A text shows in English until you write it.", Ui.Texts(d));
        Ui.Click(Ui.Button(d, "Save and edit"));
        Settle();
        Assert.Contains("Changed 0", Ui.ButtonTexts(w));
        Assert.Contains($"Missing {EnglishTexts.All.Count:N0}", Ui.ButtonTexts(w));
        var own = Assert.Single(OwnLanguages.Mine.List()).Language!;
        Assert.Equal(("th", "ภาษาไทย", 0), (own.Locale, own.Name, own.UsableCount));
        Go(LanguageSection.Page);
        Assert.Contains("Started here, 0 texts translated", Ui.Texts(w));

        (d, name, into) = Dialog();
        name.Text = "Mine";
        into.SelectedIndex = 3;
        Assert.Equal("Mine", name.Text);   // a typed name stays
        into.SelectedIndex = 0;
        Ui.Click(Ui.Button(d, "Save and edit"));
        Settle();
        Assert.Contains("Missing 0", Ui.ButtonTexts(w));
        Assert.Equal("en", OwnLanguages.Mine.Find("mine")!.Locale);

        (Window, TextBox, ComboBox) Dialog()
        {
            Ui.Click(Ui.Button(w, "Save a copy…"));
            Ui.WaitUntil(() => w.OwnedWindows.Count == 1);
            var o = w.OwnedWindows[0];
            return (o, o.GetVisualDescendants().OfType<TextBox>().First(b => Avalonia.Automation.AutomationProperties.GetName(b) == "Name"), o.GetVisualDescendants().OfType<ComboBox>().First());
        }
    }

    [AvaloniaFact]
    public void The_language_on_screen_can_be_removed_and_a_broken_file_says_why()
    {
        OwnLanguages.Mine.Copy(EnglishTexts.File, "My Eng");
        _home.Write(".ai-stackprint/languages/yours/bad.json", "{");
        var w = Open(LanguageSection.Page);
        Assert.Contains(Ui.Texts(w), t => t.StartsWith("The file is not valid JSON", StringComparison.Ordinal));
        Pick("My Eng").IsChecked = true;
        Settle();
        Go(LanguageSection.Page + ":my-eng");
        Ui.Click(Ui.Button(w, "Remove"));
        Ui.WaitUntil(() => w.OwnedWindows.Count == 1);
        Ui.Click(Ui.Button(w.OwnedWindows[0], "Remove"));
        Ui.WaitUntil(() => w.OwnedWindows.Count == 0);
        Settle();
        Assert.Equal("en", SettingsStore.Load().Language);
        Assert.True(Pick("English").IsChecked);
        Assert.Single(Directory.GetFiles(Path.Combine(DataFolder.Backups, "languages"), "*.json"));
    }

    [AvaloniaFact]
    public void A_file_is_added_after_its_review()
    {
        var path = Path.Combine(_home.Root, "th.json");
        _home.Write("th.json", """{ "version": 1, "locale": "th", "name": "ภาษาไทย", "englishName": "Thai", "strings": { "projects.title": "โปรเจกต์", "language.remove": "ลบ", "language.remove.title": "ลบ {name}?", "common.days": "วัน", "gone.text": "x" } }""");
        var w = Open(LanguageSection.Page);
        var adding = LanguageSection.AddFileAsync(new Ctx(new(), w, _ => { }, () => { }), path);
        Ui.WaitUntil(() => w.OwnedWindows.Count == 1);
        var texts = Ui.Texts(w.OwnedWindows[0]);
        Assert.Contains("ภาษาไทย · Thai", texts);
        Assert.Contains("ลบ {name}?", texts);
        Assert.Contains("{count} is missing.", texts);
        Assert.Contains("1 text is not in this version of the app and is left out.", texts);
        Ui.Click(Ui.Button(w.OwnedWindows[0], "Add"));
        Ui.WaitUntil(() => adding.IsCompleted);
        Assert.Equal("ภาษาไทย", Assert.Single(OwnLanguages.Mine.List()).Language!.Name);
    }

    /// <summary>Views live as long as the window, so a text kept in one would stay in the last language: every page is opened in English, then again after the change.</summary>
    [AvaloniaFact]
    public void Every_page_is_in_the_new_language_after_a_change()
    {
        OwnLanguages.Mine.Add(OtherLanguageTests.Language());
        string[] pages = ["Dashboard", "Apps", "App:claude-code", "Plugin", "Skill", "Command", "Agent", "Mcp", "Setup", "Hooks", "Permissions", "Usage", "Models", "Logs", "Health", "Projects", "Project:" + _home.Project,
            .. SettingsView.Pages.Select(p => "Settings:" + p.Name), "About"];
        var w = Open("Dashboard");
        foreach (var page in pages)
        {
            Go(page);
        }

        Go(LanguageSection.Page);
        Pick("Test").IsChecked = true;
        Settle();
        var english = EnglishTexts.All.Where(t => !t.Key.StartsWith("date.", StringComparison.Ordinal)).SelectMany(t => t.Value.Text.Forms.Values).Where(t => t.Any(char.IsLetter) && !t.Contains('{', StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);
        english.ExceptWith(["Search", "English", "Test", "Stop"]);   // a tool call's description in the made-up session; two languages' own names; a hook event
        var left = new List<string>();
        foreach (var page in pages)
        {
            Go(page);
            var tips = w.GetVisualDescendants().OfType<Control>().Select(c => ToolTip.GetTip(c) as string).OfType<string>();
            left.AddRange(Ui.Texts(w).Concat(tips).Where(english.Contains).Distinct().Select(t => $"{page}: {t}"));
        }

        Assert.True(left.Count == 0, string.Join("\n", left));
    }
}
