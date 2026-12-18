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

/// <summary>The Settings page on a made-up home: the update, model data and benchmark downloads answer from fake networks, and every switch works.</summary>
public sealed class SettingsFlowsTests : IDisposable
{
    private readonly FakeHome _home = new();
    private readonly HttpClient _updates = UpdateCheck.Http, _models = ModelDataUpdate.Http, _benchmarks = BenchmarkUpdate.Http;

    public void Dispose()
    {
        UpdateCheck.Http = _updates;
        ModelDataUpdate.Http = _models;
        BenchmarkUpdate.Http = _benchmarks;
        _home.Dispose();
        Toast.Host = null;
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

    private static Window OpenSettings(params string[] pages)
    {
        var w = new MainWindow { Height = 3200 };
        w.Show();
        Settle(w);
        Ui.Click(w.GetVisualDescendants().OfType<Button>().First(b => b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Settings")));
        Settle(w);
        foreach (var page in pages)
        {
            Press(w, page);   // the side menu lists the subpages while Settings is open
        }

        return w;
    }

    private static void Press(Window w, string text)
    {
        Ui.Click(w.GetVisualDescendants().OfType<Button>().First(b => b.IsEffectivelyVisible && (b.Content as string == text || b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text))));
        Settle(w);
    }

    private static ToggleSwitch Toggle(Window w, string content) =>
        w.GetVisualDescendants().OfType<ToggleSwitch>().FirstOrDefault(t => t.Content as string == content || t.GetVisualDescendants().OfType<TextBlock>().Any(x => x.Text == content))
        ?? w.GetVisualDescendants().OfType<DockPanel>().Where(d => d.Children.OfType<ToggleSwitch>().Any() && Ui.Texts(d).Contains(content)).Select(d => d.Children.OfType<ToggleSwitch>().First()).First();   // the label beside the switch

    [AvaloniaFact]
    public void The_update_model_data_and_benchmark_checks_report_what_the_network_said()
    {
        var release = new FakeNetwork(_ => FakeNetwork.Reply(HttpStatusCode.OK, """{ "tag_name": "v9.9.9", "html_url": "https://github.com/krurkrit/ai-stackprint/releases/tag/v9.9.9" }"""));
        var gone = new FakeNetwork(_ => FakeNetwork.Reply(HttpStatusCode.ServiceUnavailable));
        var refuse = new FakeNetwork(_ => FakeNetwork.Reply(HttpStatusCode.Unauthorized));
        UpdateCheck.Http = new HttpClient(release);
        ModelDataUpdate.Http = new HttpClient(gone);
        BenchmarkUpdate.Http = new HttpClient(refuse);
        var w = OpenSettings("Updates");

        Toggle(w, "Check GitHub for updates and model data once a day").IsChecked = true;
        Settle(w);
        Press(w, "Check now");
        Assert.Contains(Ui.Texts(w), t => t.Contains("9.9.9", StringComparison.Ordinal));
        Assert.True(release.Calls >= 1);

        Press(w, "Check model data now");
        Assert.True(gone.Calls >= 1);
        Assert.Contains(Ui.Texts(w), t => t.Contains("503", StringComparison.Ordinal));

        Press(w, "Benchmarks");
        Toggle(w, "Download benchmark scores once a day").IsChecked = true;
        Settle(w);
        var key = w.GetVisualDescendants().OfType<TextBox>().First(t => t.IsEffectivelyVisible && t.PasswordChar != default);
        key.Text = "secret-key";
        Press(w, "Save key");
        Press(w, "Refresh now");
        Assert.True(refuse.Calls >= 1);
        Assert.Contains(Ui.Texts(w), t => t.Contains("does not accept this key", StringComparison.Ordinal));
        Assert.DoesNotContain(Ui.Texts(w), t => t.Contains("secret-key", StringComparison.Ordinal));   // a saved key is never shown again
        Press(w, "Remove key");
        var ask = Assert.Single(w.OwnedWindows);   // asks first, Remove in the danger color
        Assert.Contains(Ui.Texts(ask), t => t.StartsWith("Remove the saved Artificial Analysis key?", StringComparison.Ordinal));
        Ui.Click(Ui.Button(ask, "Cancel"));
        Settle(w);
        Assert.Contains(w.GetVisualDescendants().OfType<Button>(), b => b.IsEffectivelyVisible && Ui.Texts(b).Contains("Remove key"));   // still saved
        Press(w, "Remove key");
        Ui.Click(Ui.Button(Assert.Single(w.OwnedWindows), "Remove"));
        Settle(w);
        Assert.DoesNotContain(w.GetVisualDescendants().OfType<Button>(), b => b.IsEffectivelyVisible && Ui.Texts(b).Contains("Remove key"));
        w.Close();
    }

    [AvaloniaFact]
    public void Every_switch_and_reset_on_the_page_works()
    {
        var colored = SettingsStore.Defaults();
        colored.Light.Accent = "#112233";
        colored.Dark.Selection = "#445566";
        colored.Light.Chart = ["#778899"];
        colored.ChartColors.Mode = Models.ChartColors.GoldenAngle;
        SettingsStore.Save(colored);
        var w = OpenSettings();
        foreach (var t in w.GetVisualDescendants().OfType<ToggleSwitch>().Where(t => t.IsEffectivelyVisible && t.Content is null).Take(8).ToList())
        {
            t.IsChecked = !t.IsChecked;
            Dispatcher.UIThread.RunJobs();
        }

        var tab = w.GetVisualDescendants().OfType<TabItem>().First(t => t.Header as string == "Colors");
        tab.IsSelected = true;   // Appearance has General and Colors tabs; Reset colors is on Colors
        Settle(w);
        Press(w, "Reset colors");
        var reset = SettingsStore.Load();   // the theme colors back to their defaults; the chart colors keep theirs
        Assert.Equal((null, null, "#778899", Models.ChartColors.GoldenAngle), (reset.Light.Accent, reset.Dark.Selection, reset.Light.Chart?.Single(), reset.ChartColors.Mode));
        Press(w, "Reset chart colors");
        reset = SettingsStore.Load();
        Assert.Equal((null, Models.ChartColors.PhaseLoop), (reset.Light.Chart, reset.ChartColors.Mode));
        Assert.True(w.GetVisualDescendants().OfType<TabItem>().First(t => t.Header as string == "Colors").IsSelected);   // the rebuilt page opens on the same tab
        Press(w, "Reset to defaults");
        Assert.Contains("Appearance", Ui.Texts(w));
        Press(w, "App visibility");
        Toggle(w, "Hide apps that are not installed").IsChecked = true;
        Settle(w);
        w.Close();
    }

    [AvaloniaFact]
    public void Settings_lists_its_subpages_in_the_side_menu_and_Back_to_app_returns()
    {
        var w = OpenSettings();
        var seen = Ui.Texts(w);
        foreach (var name in new[] { "Back to app", "App visibility", "Appearance", "Usage limits", "Tray", "Updates", "Benchmarks", "Export and import", "About" })
        {
            Assert.Contains(name, seen);
        }

        Press(w, "About");
        Assert.Contains(Ui.Texts(w), t => t.Contains("MIT License", StringComparison.Ordinal));
        Press(w, "Back to app");
        Assert.Contains("Health", Ui.Texts(w));
        Assert.DoesNotContain("Back to app", Ui.Texts(w));
        w.Close();
    }

    [AvaloniaFact]
    public void A_number_steps_with_minus_and_plus_and_the_page_stays_where_it_was_scrolled()
    {
        var w = new MainWindow { Height = 600 };
        w.Show();
        Settle(w);
        Press(w, "Settings");
        ScrollViewer Page() => w.GetVisualDescendants().OfType<ScrollViewer>().Where(v => v.IsEffectivelyVisible).MaxBy(v => v.Extent.Height)!;
        Assert.True(Page().Extent.Height > Page().Viewport.Height + 300);
        Page().Offset = new Avalonia.Vector(0, 300);
        Dispatcher.UIThread.RunJobs();

        var size = w.GetVisualDescendants().OfType<NumericUpDown>().First(n => n.IsEnabled);
        var before = size.Value;
        Ui.Click(size.GetVisualDescendants().OfType<Button>().Single(b => ToolTip.GetTip(b) as string == "Increase"));   // a change rebuilds the page
        Settle(w);
        Assert.Equal(300, Page().Offset.Y);   // not back at the top
        var again = w.GetVisualDescendants().OfType<NumericUpDown>().First(n => n.IsEnabled);
        Assert.Equal(before + again.Increment, again.Value);
        Ui.Click(again.GetVisualDescendants().OfType<Button>().Single(b => ToolTip.GetTip(b) as string == "Decrease"));
        Settle(w);
        Assert.Equal(before, w.GetVisualDescendants().OfType<NumericUpDown>().First(n => n.IsEnabled).Value);
        w.Close();
    }
}
