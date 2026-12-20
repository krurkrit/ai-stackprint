// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>What's new: the card on the first start after an update, once per version, and the dialog with the notes.</summary>
public sealed class WhatsNewViewTests : IDisposable
{
    private readonly FakeHome _home = new();

    public void Dispose()
    {
        Toast.Host = null;
        _home.Dispose();
    }

    private static AppState Updated()
    {
        var s = new AppState { Settings = SettingsStore.Defaults() };   // the switch is on by default
        s.State.LastRunVersion = "0.7.4";
        s.State.WhatsNew = new StoredNotes { Version = "0.8.0", Markdown = "## 0.8.0\n\n### New\n- Alert me\n- Keys and sign-in\n- Providers\n- History\n- Tags\n\n### Fixed\n- A menu\n- A sort\n" };
        return s;
    }

    private static (Window, Ctx) Host(AppState s)
    {
        var host = new StackPanel();
        var w = new Window { Width = 900, Height = 700, Content = host };
        Toast.Host = host;
        w.Show();
        return (w, new Ctx(s, w, _ => { }, () => { }));
    }

    [AvaloniaFact]
    public void After_an_update_the_card_shows_three_highlights_and_the_rest_once()
    {
        var s = Updated();
        var (w, x) = Host(s);
        UpdateView.AfterUpdate(x, "0.8.0");
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Installed from 0.7.4"));   // the card builds on the next layout pass
        var texts = Ui.Texts(w);
        Assert.Contains("AI Stackprint updated to 0.8.0", texts);
        Assert.Contains("Installed from 0.7.4", texts);
        Assert.Equal(3, texts.Count(t => t.StartsWith("• ", StringComparison.Ordinal)));
        Assert.Contains("and 2 more new, 2 fixed", texts);
        Assert.Equal(("0.8.0", "0.8.0"), (s.State.LastRunVersion, s.State.WhatsNewShown));

        Toast.Unpin(Toast.Host!.Children[0]);
        UpdateView.AfterUpdate(x, "0.8.0");   // the next start of the same version: nothing again
        Assert.Empty(Toast.Host.Children);
        w.Close();
    }

    [AvaloniaFact]
    public void A_first_start_a_switched_off_card_and_an_update_without_notes_show_no_card_but_remember_the_version()
    {
        foreach (var (last, on, notes) in new[] { ((string?)null, true, true), ("0.7.4", false, true), ("0.7.4", true, false) })
        {
            var s = Updated();
            s.State.LastRunVersion = last;
            s.Settings.ShowWhatsNew = on;
            s.State.WhatsNew = notes ? s.State.WhatsNew : null;
            var (w, x) = Host(s);
            UpdateView.AfterUpdate(x, "0.8.0");
            Assert.Empty(Toast.Host!.Children);
            Assert.Equal("0.8.0", s.State.LastRunVersion);   // next time it is known what the last version was
            w.Close();
        }
    }

    [AvaloniaFact]
    public void After_going_back_the_older_version_says_so_once_and_offers_the_one_it_left()
    {
        var s = Updated();
        s.State.LastRunVersion = "0.8.1";
        s.State.WentBackFrom = "0.8.1";
        s.State.SkippedVersion = "0.8.1";
        var (w, x) = Host(s);
        UpdateView.AfterUpdate(x, "0.8.0");
        Ui.WaitUntil(() => Ui.Texts(w).Contains("AI Stackprint went back to 0.8.0"));
        Assert.Contains("0.8.1 is skipped: it will not be installed on its own.", Ui.Texts(w));
        Assert.Contains("Update to 0.8.1", Ui.ButtonTexts(w));
        Assert.Null(s.State.WentBackFrom);       // once
        Assert.Equal("0.8.1", s.State.SkippedVersion);   // Dismiss keeps the skip; only Update to … clears it
        Assert.Null(s.State.JustUpdatedFrom);     // going back is not an update

        Toast.Unpin(Toast.Host!.Children[0]);
        UpdateView.AfterUpdate(x, "0.8.0");
        Assert.Empty(Toast.Host.Children);
        w.Close();
    }

    [AvaloniaFact]
    public void An_update_marks_the_start_so_a_crash_notice_can_offer_to_go_back()
    {
        var s = Updated();
        var (w, x) = Host(s);
        UpdateView.AfterUpdate(x, "0.8.0");
        Assert.Equal("0.7.4", s.State.JustUpdatedFrom);
        w.Close();
    }

    [AvaloniaFact]
    public void The_dialog_lists_every_group_with_its_count_and_offers_the_release_page()
    {
        var w = new Window { Width = 900, Height = 700 };
        w.Show();
        var opened = false;
        var notes = ReleaseNotes.Parse(Updated().State.WhatsNew!.Markdown);
        var d = Dialogs.WhatsNew(w, "0.8.0", notes, () => opened = true);
        var dlg = w.OwnedWindows.Single();
        var texts = Ui.Texts(dlg);
        Assert.Contains("What's new in AI Stackprint 0.8.0", texts);
        Assert.Contains(("New", "5"), texts.Zip(texts.Skip(1)));
        Assert.Equal(7, texts.Count(t => t.StartsWith("• ", StringComparison.Ordinal)));
        Ui.Click(Ui.Button(dlg, "Open release page"));
        Assert.True(opened);
        dlg.Close();
        Assert.True(d.IsCompleted);
        w.Close();
    }
}
