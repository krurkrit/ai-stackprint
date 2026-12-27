// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;
using System.Text;

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Settings › Language with the languages of this project: download, pick, update, copy and remove one, the daily check and its marks. GitHub is a function.</summary>
public sealed class LanguageDownloadTests : IDisposable
{
    private const string Old = "Projekte alt", New = "Projekte neu";
    private readonly FakeHome _home = new();
    private readonly HttpClient _http = LanguageUpdate.Http, _updates = UpdateCheck.Http;
    private readonly List<string> _asked = [];
    private MainWindow? _w;
    private bool _down;

    public LanguageDownloadTests() => UpdateCheck.Http = new HttpClient(new FakeNetwork(_ => throw new InvalidOperationException("the app's own update check must not run")));

    public void Dispose()
    {
        _w?.Close();
        (LanguageUpdate.Http, UpdateCheck.Http) = (_http, _updates);
        T.Use(null);
        Toast.Host = null;
        _home.Dispose();
    }

    private static string German(string title) => $$"""{ "version": 1, "locale": "de", "name": "Deutsch", "englishName": "German", "strings": { "projects.title": "{{title}}" } }""";

    private static string List(string body) =>
        $$"""{ "version": 1, "languages": [{ "file": "de.json", "locale": "de", "name": "Deutsch", "englishName": "German", "authors": [], "texts": 1, "size": 9, "date": "2099-01-02", "commit": "{{new string('b', 40)}}", "sha256": "{{LanguagePacks.Hash(Encoding.UTF8.GetBytes(body))}}" }] }""";

    /// <summary>GitHub offers German with this title.</summary>
    private void GitHub(string title) => LanguageUpdate.Http = new HttpClient(new FakeNetwork(req =>
    {
        _asked.Add(Path.GetFileName(req.RequestUri!.AbsolutePath));
        return _down ? FakeNetwork.Reply(HttpStatusCode.ServiceUnavailable) : FakeNetwork.Reply(HttpStatusCode.OK, _asked[^1] == "index.json" ? List(German(title)) : German(title));
    }));

    /// <summary>German was downloaded before; the list read last is <paramref name="listed"/>'s.</summary>
    private void Downloaded(string listed)
    {
        _home.Write(".ai-stackprint/languages/de.json", German(Old));
        _home.Write(".ai-stackprint/cache/languages.json", List(German(listed)));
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

    private RadioButton? Pick(string name) => _w!.GetVisualDescendants().OfType<RadioButton>().FirstOrDefault(r => Avalonia.Automation.AutomationProperties.GetName(r) == name);

    private bool Dot => _w!.GetVisualDescendants().OfType<Border>().Any(b => b.Name == MainWindow.LanguageDot);

    [AvaloniaFact]
    public void The_page_lists_the_languages_without_asking_anyone()
    {
        GitHub(New);
        var w = Open(LanguageSection.Page);
        Assert.Contains("ภาษาไทย - Thai", Ui.Texts(w));
        Assert.Contains("Author", Ui.Texts(w));
        Assert.Contains(LanguageFile.Contributors, Ui.Texts(w));
        Assert.Equal(LanguageList.BuiltIn.Languages.Count, Ui.Buttons(w, "Download").Count);
        Assert.Null(Pick("ภาษาไทย"));   // not here yet
        Assert.Empty(_asked);
        Assert.False(Dot);
    }

    [AvaloniaFact]
    public void A_language_is_downloaded_picked_copied_and_removed()
    {
        GitHub(Old);
        _home.Write(".ai-stackprint/cache/languages.json", List(German(Old)));
        var w = Open(LanguageSection.Page);
        Ui.Click(Ui.Button(w, "Download"));
        Settle();
        Assert.Equal(["index.json", "de.json"], _asked);
        Assert.False(Pick("Deutsch")!.IsChecked);   // downloading does not pick it

        Pick("Deutsch")!.IsChecked = true;
        Settle();
        Assert.Equal("de", SettingsStore.Load().Language);
        Assert.True(Pick("Deutsch")!.IsChecked);
        Go("Projects");
        Assert.Contains(Old, Ui.Texts(w));

        Go(LanguageSection.Page);
        Ui.Click(Ui.Buttons(w, "Save a copy…")[1]);
        Ui.WaitUntil(() => w.OwnedWindows.Count == 1);
        Assert.Equal("My Deutsch", w.OwnedWindows[0].GetVisualDescendants().OfType<TextBox>().Single().Text);
        Ui.Click(Ui.Button(w.OwnedWindows[0], "Save and edit"));
        Settle();
        var own = Assert.Single(OwnLanguages.Mine.List()).Language!;
        Assert.Equal(("My Deutsch", "de", 1), (own.Name, own.Locale, own.UsableCount));

        Go(LanguageSection.Page);
        Ui.Click(w.GetVisualDescendants().OfType<Button>().First(b => ToolTip.GetTip(b) as string == "Remove"));
        Ui.WaitUntil(() => w.OwnedWindows.Count == 1);
        Ui.Click(Ui.Button(w.OwnedWindows[0], "Remove"));
        Ui.WaitUntil(() => SettingsStore.Load().Language == "en");
        Settle();
        Assert.Null(Pick("Deutsch"));
        Assert.True(Pick("English")!.IsChecked);
        Assert.Single(Directory.GetFiles(Path.Combine(DataFolder.Backups, "languages"), "de-*.json"));
    }

    [AvaloniaFact]
    public void An_update_is_marked_and_shows_at_once_when_the_language_is_on_screen()
    {
        GitHub(New);
        Downloaded(New);
        _home.Write(".ai-stackprint/settings.json", """{ "version": 1, "language": "de" }""");
        var w = Open(LanguageSection.Page);
        Ui.WaitUntil(() => Dot);
        Assert.Contains(w.GetVisualDescendants().OfType<TextBlock>(), t => t.Inlines?.Text?.EndsWith("Update available", StringComparison.Ordinal) == true);
        Assert.Empty(_asked);   // known from the list read last
        Assert.Equal(Old, T.Get("projects.title"));

        Ui.Click(Ui.Button(w, "Update"));
        Settle();
        Ui.WaitUntil(() => T.Get("projects.title") == New);
        Settle();
        Assert.False(Dot);
        Assert.Empty(Ui.Buttons(w, "Update"));
        Assert.True(Pick("Deutsch")!.IsChecked);
    }

    [AvaloniaFact]
    public void A_failed_update_says_why_and_keeps_the_language()
    {
        GitHub(New);
        Downloaded(New);
        _down = true;
        var w = Open(LanguageSection.Page);
        Ui.Click(Ui.Button(w, "Update"));
        Settle();
        Assert.Contains("Not updated, the version you have is kept: GitHub answered 503.", Ui.Texts(w));
        Assert.NotNull(Pick("Deutsch"));

        Ui.Click(Ui.Button(w, "Check now"));
        Settle();
        Assert.Contains("GitHub answered 503.", Ui.Texts(w));
        _down = false;
        Ui.Click(Ui.Button(w, "Retry"));
        Settle();
        Assert.Contains("1 language has an update.", Ui.Texts(w));
    }

    /// <summary>With only this check on: neither the app's own update check nor the check of apps and skills has to be.</summary>
    [AvaloniaFact]
    public void The_daily_check_shows_an_update_on_the_Dashboard_and_installs_nothing()
    {
        GitHub(New);
        Downloaded(Old);
        _home.Write(".ai-stackprint/settings.json", """{ "version": 1, "checkLanguages": true }""");
        var w = Open("Dashboard");
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1 language has an update: Deutsch"), 20000);
        Assert.Equal(["index.json"], _asked);
        Assert.Contains(Old, File.ReadAllText(Path.Combine(_home.Root, ".ai-stackprint", "languages", "de.json")), StringComparison.Ordinal);
        Assert.NotNull(StateStore.Load().LanguagesCheckedUtc);

        Go(LanguageSection.Page);
        Assert.True(Dot);
        _w!.Close();
        Open("Dashboard");
        Settle();
        Assert.Equal(["index.json"], _asked);   // once a day
    }

    [AvaloniaFact]
    public void A_damaged_file_says_why_and_can_be_downloaded_again()
    {
        GitHub(Old);
        Downloaded(Old);
        _home.Write(".ai-stackprint/languages/de.json", "{");
        _home.Write(".ai-stackprint/settings.json", """{ "version": 1, "language": "de" }""");
        var w = Open(LanguageSection.Page);
        Assert.True(Pick("English")!.IsChecked);
        Assert.Contains(Ui.Texts(w), t => t.StartsWith("The file is not valid JSON", StringComparison.Ordinal));
        Ui.Click(Ui.Button(w, "Download"));
        Settle();
        Ui.WaitUntil(() => Pick("Deutsch")?.IsChecked == true);
        Assert.Equal(Old, T.Get("projects.title"));
    }
}
