// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The Health row about how long Claude Code keeps its session files: its button, the confirm's text, and the row going after a save.</summary>
public sealed class HealthCleanupTests
{
    private const string SetTo90 = "Set to 90 days";
    private readonly List<Item> _opened = [];

    private static readonly Item _settings = new("Config", "settings.json", "Settings", "", "User", Path.Combine("home", ".claude", "settings.json")) { App = "claude-code" };

    private static HealthIssue Keep() =>
        new("Config files", "settings.json", "claude-code", new Finding(Phrase.Raw("Claude Code deletes its session files after 30 days (cleanupPeriodDays is not set), so Usage keeps only the counts of older days."), false), _settings)
        {
            Fix = CleanupPeriod.Fix
        };

    private (Window Window, HealthView View, AppState State) Show()
    {
        var s = new AppState
        {
            Health =
            [
                Keep(),
                new HealthIssue("Config files", "settings.json", "claude-code", new Finding(Phrase.Raw("Hooks run a script that is missing."), true), _settings),
                new HealthIssue("Skills", "review", "claude-code", new Finding(Phrase.Raw("No description."), true))
            ],
            ProjectHealth = []
        };
        var w = new Window { Width = 1200, Height = 800 };
        var x = new Ctx(s, w, _ => { }, () => { }) { Limits = new LimitsService(() => s.Settings), Open = _opened.Add };
        var view = new HealthView(x);
        w.Content = view.Build();
        w.Show();
        Dispatcher.UIThread.RunJobs();
        return (w, view, s);
    }

    [AvaloniaFact]
    public void Only_the_row_with_a_fix_has_its_button()
    {
        var (w, _, _) = Show();
        Assert.Single(Ui.ButtonTexts(w), t => t == SetTo90);   // not on the other config row, and no column on the Skills card
        Assert.Contains("Hooks run a script that is missing.", Ui.Texts(w));
        w.Close();
    }

    [AvaloniaFact]
    public void The_button_does_not_open_the_row_and_a_row_with_nothing_left_to_change_goes()
    {
        var (w, _, s) = Show();
        Ui.ClickText(w, SetTo90);   // a real click: the button takes it, the row under it does not open Claude Code's page
        Ui.WaitUntil(() => !Ui.ButtonTexts(w).Contains(SetTo90));   // no Claude Code in this state's apps: nothing to change, so the row goes without asking
        Assert.Empty(_opened);
        Assert.DoesNotContain(s.Health, i => i.Fix != null);
        Assert.Contains("Hooks run a script that is missing.", Ui.Texts(w));
        w.Close();
    }

    [AvaloniaFact]
    public void After_a_save_the_row_goes_at_once()
    {
        var (w, view, s) = Show();
        view.Drop(s.Health[0]);
        Assert.DoesNotContain(SetTo90, Ui.ButtonTexts(w));
        Assert.Equal(2, s.Health.Count);
        w.Close();
    }

    [AvaloniaFact]
    public void The_confirm_says_the_exact_change_what_the_logs_take_and_the_backup()
    {
        var home = Path.Combine(Path.GetTempPath(), "home");
        var file = Path.Combine(home, ".claude", "settings.json");
        var shown = "~" + Path.DirectorySeparatorChar + Path.Combine(".claude", "settings.json");
        var stamp = new ConfigEditor.Stamp(DateTime.UnixEpoch, 2);
        const long Big = 1_288_490_189;   // 1.2 GB

        var adds = HealthView.Ask(new CleanupPeriod.Change(file, "{}", stamp, null, Big), home);
        Assert.StartsWith($"Adds \"cleanupPeriodDays\": 90 to {shown}.", adds, StringComparison.Ordinal);
        Assert.Contains("for 90 days instead of 30.", adds, StringComparison.Ordinal);
        Assert.Contains($"Its session logs take {LogViewer.Size(Big)} now; 90 days may take about 3 times as much.", adds, StringComparison.Ordinal);
        Assert.EndsWith("The file is copied to the backups folder first, and nothing is written if it changes before you save.", adds, StringComparison.Ordinal);
        Assert.Equal("1.2 GB", LogViewer.Size(Big).Replace(',', '.'));

        var changes = HealthView.Ask(new CleanupPeriod.Change(file, "{\"cleanupPeriodDays\": 14}", stamp, 14, Big), home);
        Assert.StartsWith($"Changes cleanupPeriodDays from 14 to 90 in {shown}.", changes, StringComparison.Ordinal);
        Assert.Contains("instead of 14. ", changes, StringComparison.Ordinal);
        Assert.Contains("may take about 6 times as much.", changes, StringComparison.Ordinal);

        var creates = HealthView.Ask(new CleanupPeriod.Change(file, null, null, null, 0), home);
        Assert.StartsWith($"Creates {shown} with \"cleanupPeriodDays\": 90.", creates, StringComparison.Ordinal);
        Assert.DoesNotContain("session logs take", creates, StringComparison.Ordinal);   // nothing measured: no size
        Assert.EndsWith("Nothing else is written.", creates, StringComparison.Ordinal);

        Assert.Contains("may take a little more.", HealthView.Ask(new CleanupPeriod.Change(file, "{}", stamp, 80, Big), home), StringComparison.Ordinal);
    }
}
