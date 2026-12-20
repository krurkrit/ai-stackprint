// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Updating this app: the Update button, Update automatically, its card, and installing on quit. GitHub answers from a fake network; the installer is a fake.</summary>
public sealed class AppUpdateTests : IDisposable
{
    private const string Daily = "Check GitHub for updates and model data once a day";
    private readonly FakeHome _home = new();
    private readonly HttpClient _updates = UpdateCheck.Http, _models = ModelDataUpdate.Http;
    private readonly IAppUpdater _real = SelfUpdate.Updater;
    private readonly Fake _fake = new();

    public AppUpdateTests()
    {
        UpdateCheck.Http = new HttpClient(new FakeNetwork(_ => FakeNetwork.Reply(HttpStatusCode.OK,
            """{ "tag_name": "v9.9.9", "html_url": "https://github.com/krurkrit/ai-stackprint/releases/tag/v9.9.9" }""")));
        ModelDataUpdate.Http = new HttpClient(new FakeNetwork(_ => FakeNetwork.Reply(HttpStatusCode.ServiceUnavailable)));
        SelfUpdate.Updater = _fake;
        SelfUpdate.Downloaded = null;
    }

    public void Dispose()
    {
        UpdateCheck.Http = _updates;
        ModelDataUpdate.Http = _models;
        SelfUpdate.Updater = _real;
        SelfUpdate.Downloaded = null;
        _home.Dispose();
        Toast.Host = null;
    }

    /// <summary>An installer that finds 9.9.9, "downloads" it at once and records what the app asked of it.</summary>
    private sealed class Fake : IAppUpdater
    {
        public bool CanInstall { get; set; } = true;
        public int Downloads { get; private set; }
        public int Restarts { get; private set; }
        public int Applied { get; private set; }

        public Task<Version?> FindAsync() => Task.FromResult<Version?>(new Version(9, 9, 9));

        public Task<IReadOnlyList<Version>> EarlierAsync() => Task.FromResult<IReadOnlyList<Version>>([new Version(0, 8, 0), new Version(0, 7, 4)]);

        public Version? Target { get; private set; }

        public Task<Version?> FindEarlierAsync(Version target)
        {
            Target = target;
            return Task.FromResult<Version?>(target);
        }

        public Task DownloadAsync(Action<int> progress, CancellationToken ct)
        {
            Downloads++;
            progress(100);
            return Task.CompletedTask;
        }

        public void Restart() => Restarts++;

        public void ApplyOnExit() => Applied++;
    }

    private static void Settle(Window w)
    {
        var idle = DateTime.MaxValue;
        Ui.WaitUntil(() =>
        {
            if (w.GetVisualDescendants().Any(v => v.Classes.Contains(Ui.BusyClass) && v.IsEffectivelyVisible)) { idle = DateTime.MaxValue; }
            else if (idle == DateTime.MaxValue) { idle = DateTime.UtcNow; }
            return DateTime.UtcNow - idle > TimeSpan.FromMilliseconds(400);
        }, 20000);
    }

    private static Window OpenUpdates()
    {
        var w = new MainWindow { Height = 3200 };
        w.Show();
        Settle(w);
        Press(w, "Settings");
        Press(w, "Updates");
        return w;
    }

    private static void Press(Window w, string text)
    {
        Ui.Click(w.GetVisualDescendants().OfType<Button>().First(b => b.IsEffectivelyVisible && (b.Content as string == text || b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text))));
        Settle(w);
    }

    private static ToggleSwitch Toggle(Window w, string label) =>
        w.GetVisualDescendants().OfType<ToggleSwitch>().FirstOrDefault(t => Ui.Texts(t).Contains(label))
        ?? w.GetVisualDescendants().OfType<DockPanel>().Where(d => d.Children.OfType<ToggleSwitch>().Any() && Ui.Texts(d).Contains(label)).Select(d => d.Children.OfType<ToggleSwitch>().First()).First();

    private static bool Shows(Window w, string text) => Ui.Texts(w).Any(t => t.Contains(text, StringComparison.Ordinal));

    [AvaloniaFact]
    public void Check_now_offers_Update_which_downloads_and_offers_Restart()
    {
        var w = OpenUpdates();
        var auto = Toggle(w, "Update automatically");
        Assert.False(auto.FindAncestorOfType<DockPanel>()!.IsEnabled);   // needs the daily check

        Toggle(w, Daily).IsChecked = true;
        Settle(w);
        Assert.True(auto.FindAncestorOfType<DockPanel>()!.IsEnabled);
        Ui.WaitUntil(() => Shows(w, "AI Stackprint 9.9.9 is available"));   // the daily check's notice: Update automatically is off
        Assert.Equal(0, _fake.Downloads);

        Press(w, "Check now");
        Assert.Contains(Ui.ButtonTexts(w), b => b == "Update");
        Press(w, "Update");
        Ui.WaitUntil(() => Shows(w, "Ready, restart to finish"));
        Assert.Equal((1, new Version(9, 9, 9)), (_fake.Downloads, SelfUpdate.Downloaded));

        Press(w, "Restart");
        Assert.Equal(1, _fake.Restarts);
        SelfUpdate.ApplyOnQuit();
        Assert.Equal(0, _fake.Applied);   // Restart already started the updater
        w.Close();
    }

    [AvaloniaFact]
    public void Update_automatically_downloads_after_the_daily_check_and_installs_on_quit()
    {
        _home.Write(".ai-stackprint/settings.json", """{ "version": 1, "checkUpdates": true, "autoUpdate": true }""");
        var w = new MainWindow { Height = 3200 };
        w.Show();
        Ui.WaitUntil(() => Shows(w, "Ready, restart to finish"), 20000);
        Assert.Equal(1, _fake.Downloads);
        Assert.False(Shows(w, "AI Stackprint 9.9.9 is available"));   // no question first

        Press(w, "Later");
        Assert.Equal(0, _fake.Restarts);   // never restarts on its own
        SelfUpdate.ApplyOnQuit();
        SelfUpdate.ApplyOnQuit();
        Assert.Equal(1, _fake.Applied);
        w.Close();
    }

    [AvaloniaFact]
    public void A_copy_that_cannot_install_explains_and_offers_only_the_release_page()
    {
        _fake.CanInstall = false;
        var w = OpenUpdates();
        Assert.True(Shows(w, "Update automatically works only in a copy put in place by the installer"));
        Assert.DoesNotContain("Update automatically", Ui.Texts(w));

        Press(w, "Check now");
        Assert.Contains(Ui.ButtonTexts(w), b => b == "Release page");
        Assert.DoesNotContain(Ui.ButtonTexts(w), b => b == "Update");
        Assert.DoesNotContain(Ui.ButtonTexts(w), b => b == "Show earlier versions");   // it cannot replace itself: no Go back either
        w.Close();
    }

    [AvaloniaFact]
    public void Go_back_lists_the_earlier_versions_on_a_click_asks_first_and_downloads_the_one_chosen()
    {
        var w = OpenUpdates();
        Assert.DoesNotContain("Go back…", Ui.ButtonTexts(w));   // the list is read from GitHub only when asked for
        Press(w, "Show earlier versions");
        var pick = w.GetVisualDescendants().OfType<ComboBox>().Single(c => c.ItemsSource is IEnumerable<string>);
        Assert.Equal(["0.8.0", "0.7.4"], ((IEnumerable<string>)pick.ItemsSource!).ToList());

        Ui.Click(Ui.Button(w, "Go back…"));
        Ui.WaitUntil(() => w.OwnedWindows.Count == 1);
        var confirm = w.OwnedWindows[0];
        Assert.Contains("Go back to AI Stackprint 0.8.0?", Ui.Texts(confirm));
        Assert.Equal(0, _fake.Downloads);   // nothing before the confirm
        Ui.Click(Ui.Button(confirm, "Go back to 0.8.0"));
        Ui.WaitUntil(() => Shows(w, "Ready, restart to go back"));
        Assert.Equal((1, new Version(0, 8, 0)), (_fake.Downloads, _fake.Target));
        Assert.Equal(new Version(0, 8, 0), SelfUpdate.Downloaded);
        var state = StateStore.Load();
        Assert.Equal((UpdateCheck.Label, UpdateCheck.Label), (state.SkippedVersion, state.WentBackFrom));   // the version left is skipped; the next start says so
        Assert.Single(Directory.GetDirectories(DataFolder.Backups, "version-*"));   // settings and state copied first

        Press(w, "Restart");
        Assert.Equal(1, _fake.Restarts);
        w.Close();
    }

    [AvaloniaFact]
    public void Cancel_in_the_confirm_downloads_nothing()
    {
        var w = OpenUpdates();
        Press(w, "Show earlier versions");
        Ui.Click(Ui.Button(w, "Go back…"));
        Ui.WaitUntil(() => w.OwnedWindows.Count == 1);
        Ui.Click(Ui.Button(w.OwnedWindows[0], "Cancel"));
        Ui.WaitUntil(() => w.OwnedWindows.Count == 0);
        Assert.Equal((0, null), (_fake.Downloads, _fake.Target));
        Assert.Null(StateStore.Load().WentBackFrom);
        w.Close();
    }

    [Fact]
    public void Quitting_with_nothing_downloaded_starts_no_updater()
    {
        SelfUpdate.ApplyOnQuit();
        Assert.Equal(0, _fake.Applied);
    }
}
