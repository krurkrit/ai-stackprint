// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The Dashboard's Updates card: each kind with updates, the first five, what cannot be checked, a source that failed, and the pages it opens.</summary>
public sealed class DashboardUpdatesTests
{
    private static readonly string _deploy = Path.Combine(Path.GetTempPath(), "dashboard-updates", "deploy");
    private readonly List<string> _went = [], _browsed = [];
    private readonly List<Item> _opened = [];

    private static UpdateItem Plugin(string name, string status = UpdateStatus.Available) =>
        new("Plugin", name, name, "claude-code", "1.0.0", status == UpdateStatus.Available ? "1.1.0" : null, status, status == UpdateStatus.Unknown ? Phrase.Raw("no marketplace of this name is set up") : null);

    /// <summary>Two apps, four plugins and a cloned skill with a newer version; two plugins that cannot be checked.</summary>
    private static Dictionary<string, SourceResult> Sources(bool npmOk = true) => new()
    {
        ["npm"] = new(DateTime.UtcNow, npmOk, Phrase.Raw(npmOk ? "2 updates" : "Could not reach registry.npmjs.org: No such host is known. The last result is kept."),
        [
            new("App", "@anthropic-ai/claude-code", "Claude Code", "claude-code", "2.0.14", "2.0.21", UpdateStatus.Available),
            new("App", "@google/gemini-cli", "Gemini CLI", "gemini-cli", "0.8.2", "0.9.0", UpdateStatus.Available),
        ]),
        ["marketplace"] = new(DateTime.UtcNow, true, Phrase.Raw("4 updates"),
            [Plugin("git-helper@mk"), Plugin("pdf-tools@mk"), Plugin("alpha@mk"), Plugin("beta@mk"), Plugin("mine@local", UpdateStatus.Unknown), Plugin("notes@local", UpdateStatus.Unknown)]),
        ["git"] = new(DateTime.UtcNow, true, Phrase.Raw("1 update"), [new("Skill", _deploy, "deploy", "claude-code", "a1b2c3d4e5f6", "e4f5a6b7c8d9", UpdateStatus.Available, null, Phrase.Raw("git clone")) { Changes = 0 }]),
    };

    private static AppState State(bool on = true, Dictionary<string, SourceResult>? sources = null)
    {
        var s = new AppState
        {
            Defs = [new AppDefinition { Id = "claude-code", Name = "Claude Code" }, new AppDefinition { Id = "gemini-cli", Name = "Gemini CLI" }],
            Apps = [new AppInfo("claude-code", "Claude Code", "agent", null, true, null), new AppInfo("gemini-cli", "Gemini CLI", "cli", null, true, null)],
            Items =
            [
                new Item("Plugin", "git-helper@mk", "Git tools", "Claude Code", "User", "/p/git-helper") { App = "claude-code", Scope = "user", Version = "1.0.0" },
                new Item("Skill", "deploy", "", "Claude Code", "User", Path.Combine(_deploy, "SKILL.md")) { App = "claude-code" },
            ],
            Updates = new(DateTime.UtcNow, sources ?? Sources())
        };
        s.Settings.CheckItemUpdates = on;
        return s;
    }

    private (Window W, Ctx X) Show(AppState s)
    {
        var w = new Window { Width = 1200, Height = 900 };
        var x = new Ctx(s, w, _went.Add, () => { }) { Limits = new LimitsService(() => s.Settings), BrowseUpdates = _browsed.Add, Open = _opened.Add };
        w.Content = DashboardView.Build(x);
        w.Show();
        Dispatcher.UIThread.RunJobs();
        return (w, x);
    }

    private static Border? Card(Visual root) => root.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == DashboardView.UpdatesName);

    private static Button CheckNow(Visual card) => card.GetVisualDescendants().OfType<Button>().Single(b => ToolTip.GetTip(b) as string == "Check now");

    /// <summary>A real mouse click on a text inside the card (the same names show elsewhere on the Dashboard).</summary>
    private static void Click(Window w, string text)
    {
        // The other cards still load: one that fills in between would move this one away from under the click
        Ui.WaitUntil(() => !w.GetVisualDescendants().Any(v => v.Classes.Contains(Ui.BusyClass) && v.IsEffectivelyVisible), 60000);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        var cell = Card(w)!.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == text);
        cell.BringIntoView();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        var at = cell.TranslatePoint(new Point(2, 2), w)!.Value;
        w.MouseDown(at, MouseButton.Left);
        w.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void The_card_shows_each_kind_the_first_five_and_how_many_more()
    {
        var (w, _) = Show(State());
        var texts = Ui.Texts(Card(w)!);

        Assert.StartsWith("Checked today ", texts.Single(t => t.StartsWith("Checked ", StringComparison.Ordinal)));
        Assert.Equal(["Apps", "Plugins", "Skills"], texts.Where(t => t is "Apps" or "Plugins" or "Skills"));
        Assert.Equal(["Claude Code", "Gemini CLI", "alpha@mk", "beta@mk", "git-helper@mk"], texts.Where(t => t is "Claude Code" or "Gemini CLI" || t.EndsWith("@mk", StringComparison.Ordinal)));   // in order; pdf-tools@mk is past the five
        Assert.Contains("2.0.14 → 2.0.21", texts);
        Assert.DoesNotContain("deploy", texts);                         // the sixth and seventh are counted, not listed
        Assert.Contains("… and 2 more: 1 plugin, 1 skill", texts);
        Assert.Contains("2 plugins cannot be checked.", texts);
        Assert.True(CheckNow(Card(w)!).IsEnabled);
        w.Close();
    }

    [AvaloniaFact]
    public void With_the_check_off_there_is_no_card()
    {
        var (w, _) = Show(State(on: false));

        Assert.Null(Card(w));
        w.Close();
    }

    [AvaloniaFact]
    public void Never_checked_says_so_and_offers_Check_now()
    {
        var s = State();
        s.Updates = UpdateReport.Empty;
        var (w, _) = Show(s);
        var texts = Ui.Texts(Card(w)!);

        Assert.Contains("Not checked yet", texts);
        Assert.Contains("Check now asks the sources allowed in Settings › Updates for the latest versions.", texts);
        Assert.DoesNotContain("Everything that can be checked is up to date.", texts);
        Assert.True(CheckNow(Card(w)!).IsEnabled);
        w.Close();
    }

    [AvaloniaFact]
    public void Everything_up_to_date_is_a_short_card()
    {
        var s = State(sources: new()
        {
            ["marketplace"] = new(DateTime.UtcNow, true, Phrase.Raw("Up to date"), [Plugin("git-helper@mk", UpdateStatus.UpToDate), Plugin("mine@local", UpdateStatus.Unknown)])
        });
        var (w, _) = Show(s);
        var texts = Ui.Texts(Card(w)!);

        Assert.Contains("Everything that can be checked is up to date.", texts);
        Assert.Contains("1 plugin cannot be checked.", texts);
        Assert.DoesNotContain("Plugins", texts);                        // no bar, no list
        Assert.DoesNotContain("Version", texts);
        w.Close();
    }

    [AvaloniaFact]
    public void A_source_that_failed_keeps_its_last_result_with_a_warning()
    {
        var (w, _) = Show(State(sources: Sources(npmOk: false)));
        var texts = Ui.Texts(Card(w)!);

        Assert.Contains("Could not reach registry.npmjs.org: No such host is known. The last result is kept.", texts);
        Assert.Contains("Apps", texts);                                  // the apps' last result stays
        Assert.Contains("2.0.14 → 2.0.21", texts);
        w.Close();
    }

    [AvaloniaFact]
    public void While_a_check_runs_the_last_result_stays_with_a_spinner_and_Check_now_waits()
    {
        var s = State();
        s.CheckingUpdates = true;
        var (w, _) = Show(s);
        var texts = Ui.Texts(Card(w)!);

        Assert.Contains("Checking…", texts);
        Assert.Contains("Plugins", texts);
        Assert.False(CheckNow(Card(w)!).IsEnabled);
        w.Close();
    }

    [AvaloniaFact]
    public void Only_the_card_is_drawn_again_when_a_check_starts_or_ends()
    {
        var s = State();
        var (w, x) = Show(s);
        var page = (Control)w.Content!;
        var changes = page.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "dashboard-changes");

        s.CheckingUpdates = true;
        Assert.True(DashboardView.ShowUpdates(page, x));
        Dispatcher.UIThread.RunJobs();
        Assert.Contains("Checking…", Ui.Texts(Card(w)!));
        Assert.Same(changes, page.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "dashboard-changes"));   // the rest of the Dashboard stays as it is

        s.Settings.CheckItemUpdates = false;
        Assert.True(DashboardView.ShowUpdates(page, x));
        Dispatcher.UIThread.RunJobs();
        Assert.Null(Card(w));
        Assert.False(DashboardView.ShowUpdates(page, x));                // no card to draw again: the caller draws its page
        w.Close();
    }

    [AvaloniaFact]
    public void A_kind_opens_its_page_showing_only_updates_and_an_update_opens_where_its_Update_button_is()
    {
        var (w, _) = Show(State());

        Click(w, "Plugins");
        Assert.Equal(["Plugin"], _browsed);
        Click(w, "Claude Code");
        Assert.Equal(["App:claude-code"], _went);
        Click(w, "git-helper@mk");
        Assert.Equal("git-helper@mk", Assert.Single(_opened).Name);
        w.Close();
    }

    [AvaloniaFact]
    public void The_pages_it_opens_show_only_what_has_a_newer_version()
    {
        var s = State();
        s.Items.Add(new Item("Plugin", "pdf-tools@mk", "PDFs", "Claude Code", "User", "/p/pdf-tools") { App = "claude-code", Scope = "user", Version = "1.1.0" });
        s.Updates = new(DateTime.UtcNow, new()
        {
            ["npm"] = new(DateTime.UtcNow, true, Phrase.Raw("1 update"),
            [
                new("App", "@anthropic-ai/claude-code", "Claude Code", "claude-code", "2.0.14", "2.0.21", UpdateStatus.Available),
                new("App", "@google/gemini-cli", "Gemini CLI", "gemini-cli", "0.9.0", "0.9.0", UpdateStatus.UpToDate),
            ]),
            ["marketplace"] = new(DateTime.UtcNow, true, Phrase.Raw("1 update"), [Plugin("git-helper@mk"), Plugin("pdf-tools@mk", UpdateStatus.UpToDate)]),
        });
        s.Settings.HideNotInstalled = false;
        var w = new Window { Width = 1600, Height = 800 };
        var x = new Ctx(s, w, _ => { }, () => { });
        var plugins = new LibraryView(x, "Plugin");
        plugins.OnlyUpdates();
        w.Content = plugins.Build();
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("git-helper@mk"));
        Assert.DoesNotContain("pdf-tools@mk", Ui.Texts(w));

        var apps = new AppsView(x);
        apps.OnlyUpdates();
        w.Content = apps.Build();
        Dispatcher.UIThread.RunJobs();
        var texts = Ui.Texts(w);
        Assert.Contains("Claude Code", texts);
        Assert.DoesNotContain("Gemini CLI", texts);
        w.Close();
    }
}
