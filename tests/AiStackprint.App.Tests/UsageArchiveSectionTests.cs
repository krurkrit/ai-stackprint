// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Settings › Usage archive: what is saved, the days kept and clearing it.</summary>
public sealed class UsageArchiveSectionTests : IDisposable
{
    private readonly FakeHome _home = new();   // saving a setting writes settings.json: in a made-up home, never this machine's
    private readonly string _tmp = Directory.CreateTempSubdirectory("aiarchiveui-").FullName;

    public void Dispose()
    {
        _home.Dispose();
        Directory.Delete(_tmp, true);
    }

    private (Ctx X, AppState S, UsageArchive A) Make(bool saved)
    {
        var s = new AppState { Defs = [new AppDefinition { Id = "demo", Name = "Demo App" }], Settings = SettingsStore.Defaults() };
        var archive = new UsageArchive(Path.Combine(_tmp, "usage"), () => s.Settings.UsageArchiveDays);
        if (saved)
        {
            var day = DateOnly.FromDateTime(DateTime.Today.AddDays(-3));
            archive.Save("demo", new UsageResult([new(day, "x-model", "p", 700, 300, 0, 0, 0, 4, 0)], 1, 1, false));
        }

        var limits = new LimitsService(() => s.Settings, new LimitHistory(Path.Combine(_tmp, "limits")));
        return (new Ctx(s, new Window(), _ => { }, () => { }) { Archive = archive, Limits = limits }, s, archive);
    }

    [AvaloniaFact]
    public void It_shows_what_is_saved_and_which_days_are_kept()
    {
        var (x, _, a) = Make(true);
        var w = new Window { Content = UsageArchiveSection.Build(x), Width = 900, Height = 700 };
        w.Show();

        var texts = Ui.Texts(w);
        Assert.Contains("Usage archive", texts);
        Assert.Contains(texts, t => t.StartsWith("Saved: ", StringComparison.Ordinal) && t.Contains("Demo App", StringComparison.Ordinal));
        Assert.Contains("90 days", texts);
        Assert.Contains("60 days", texts);
        Assert.Contains("30 days", texts);
        Assert.Contains("Folder: " + a.Folder, texts);
        Assert.Contains("Open folder", Ui.ButtonTexts(w));
        w.Close();
    }

    [AvaloniaFact]
    public void Nothing_saved_says_so_and_a_changed_number_of_days_is_saved_and_applied()
    {
        var (x, s, a) = Make(false);
        var w = new Window { Content = UsageArchiveSection.Build(x), Width = 900, Height = 700 };
        w.Show();
        Assert.Contains("Nothing is saved yet.", Ui.Texts(w));

        var old = DateOnly.FromDateTime(DateTime.Today.AddDays(-50));
        a.Save("demo", new UsageResult([new(old, "x-model", "p", 1, 1, 0, 0, 0, 1, 0)], 1, 1, false));
        Ui.ClickText(w, "30 days");

        Assert.Equal(30, s.Settings.UsageArchiveDays);
        Assert.Empty(a.Read("demo", DateOnly.MinValue, DateOnly.MaxValue).Buckets);   // 50 days ago is past 30: gone at once
        w.Close();
    }

    [AvaloniaFact]
    public void A_value_set_in_the_file_that_is_not_offered_is_shown_too()
    {
        var (x, s, _) = Make(false);
        s.Settings.UsageArchiveDays = 45;
        var w = new Window { Content = UsageArchiveSection.Build(x), Width = 900, Height = 700 };
        w.Show();
        Assert.Contains("45 days", Ui.Texts(w));
        w.Close();
    }
}
