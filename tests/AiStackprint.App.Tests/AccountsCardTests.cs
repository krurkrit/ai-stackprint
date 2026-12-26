// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>A second Claude Code account: the app page's Account drop-down and Accounts card, and the Dashboard's offer.</summary>
public sealed class AccountsCardTests
{
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");

    private static AppState State(FakeHome home, bool added)
    {
        home.Write(".claude-work/settings.json", "{}");
        home.Write(".claude-work/skills/work-notes/SKILL.md", "---\nname: work-notes\ndescription: Notes for work\n---\nWrite notes.\n");
        var s = new AppState { Defs = [AppCatalog.BuiltIn().Single(d => d.Id == "claude-code")], Settings = SettingsStore.Defaults() };
        if (added)
        {
            s.Settings.LimitAccounts.Add(new("claude-code", "work", Path.Combine(home.Root, ".claude-work")));
        }

        var r = Scanner.Collect(LimitAccounts.With(s.Defs, s.Settings), []);
        (s.Items, s.Apps) = (r.Items, r.Apps);
        s.FoundAccounts = LimitAccounts.Found(s.Defs, s.Settings, s.State.AccountsDeclined);
        return s;
    }

    private static void Shot(Window w, string name)
    {
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            Ui.SaveFrame(w, Path.Combine(_out, name + ".png"));
        }
    }

    [AvaloniaFact]
    public void The_app_page_shows_all_accounts_or_one()
    {
        using var home = new FakeHome();
        var s = State(home, added: true);
        var w = new Window { Width = 1280, Height = 1100 };
        AppDetailView? view = null;
        var x = new Ctx(s, w, v => w.Content = view!.Build(v["App:".Length..]), () => { }) { Limits = new LimitsService(() => s.Settings) };
        view = new AppDetailView(x);
        x.Go("App:claude-code");
        w.Show();

        Ui.WaitUntil(() => Ui.Texts(w).Contains("work-notes"));
        Assert.Contains("pdf-tools", Ui.Texts(w));
        Assert.Contains("Accounts", Ui.Texts(w));
        Shot(w, "accounts-app-page");
        ComboBox Pick() => w.GetVisualDescendants().OfType<ComboBox>().First(c => c.ItemsSource is string[] a && a[0] == "All accounts");
        Assert.Equal(["All accounts", "Default", "work"], Pick().ItemsSource!.Cast<string>());

        Pick().SelectedIndex = 2;
        Ui.WaitUntil(() => Ui.Texts(w).Contains("work-notes") && !Ui.Texts(w).Contains("pdf-tools"));

        Pick().SelectedIndex = 1;
        Ui.WaitUntil(() => Ui.Texts(w).Contains("pdf-tools") && !Ui.Texts(w).Contains("work-notes"));
        w.Close();
    }

    [AvaloniaFact]
    public void A_found_folder_is_offered_and_Not_now_ends_it()
    {
        using var home = new FakeHome();
        var s = State(home, added: false);
        var w = new Window { Width = 900, Height = 200 };
        var x = new Ctx(s, w, _ => { }, () => { });
        w.Content = AccountsCard.Offer(x);
        w.Show();

        Assert.Contains("Found another Claude Code folder", Ui.Texts(w));
        Shot(w, "accounts-offer");
        Ui.Click(Ui.Button(w, "Not now"));

        Assert.Null(AccountsCard.Offer(x));
        Assert.Empty(LimitAccounts.Found(s.Defs, s.Settings, s.State.AccountsDeclined));
        w.Close();
    }
}
