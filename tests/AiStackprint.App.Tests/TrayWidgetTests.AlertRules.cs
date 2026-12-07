// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Settings › Alerts (Send alerts, Pause, the rules) and the rule dialog: groups, values, the preview with a reading, Send a test.</summary>
public sealed partial class TrayWidgetTests
{
    private static Button Labeled(Control root, string text) =>
        root.GetVisualDescendants().OfType<Button>().First(b => b.Content as string == text || Ui.Texts(b).Contains(text));

    /// <summary>The switch of the rule row that shows <paramref name="name"/>.</summary>
    private static ToggleSwitch RuleSwitch(Control root, string name) =>
        root.GetVisualDescendants().OfType<Grid>().Where(g => g.Children.OfType<ToggleSwitch>().Any() && Ui.Texts(g).Contains(name)).Select(g => g.Children.OfType<ToggleSwitch>().First()).First();

    private (AppHost Host, Window Page, Ctx Ctx) AlertsPage()
    {
        var h = Host(tray: true);
        var page = new Window { Width = 900, Height = 1400 };
        var ctx = new Ctx(h.S, page, _ => { }, () => { }) { Limits = h.Limits, Host = h };
        page.Content = new ScrollViewer { Content = AlertsSection.Build(ctx) };
        page.Show();
        Dispatcher();
        return (h, page, ctx);
    }

    [AvaloniaFact]
    public void Settings_alerts_lists_the_rules_and_send_alerts_greys_them_out()
    {
        var (h, page, _) = AlertsPage();
        var texts = Ui.Texts(page);
        Assert.Contains("Short window nearly full", texts);
        Assert.Contains("When the long window resets", texts);
        Assert.Contains("5 rules · 5 on · 20 at most", texts);
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            page.CaptureRenderedFrame()?.Save(Path.Combine(_out, "feature-settings-alerts.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
        }

        RuleSwitch(page, "Limit resets").IsChecked = false;
        Dispatcher();
        Assert.False(h.S.Settings.AlertRules.Single(r => r.Id == "reset").On);
        Assert.Contains("5 rules · 4 on · 20 at most", Ui.Texts(page));

        Assert.True(RuleSwitch(page, "Runs out early").IsEffectivelyEnabled);
        Sw(page, "Send alerts").IsChecked = false;   // the rules grey out, and the tray menu has nothing to pause
        Assert.False(RuleSwitch(page, "Runs out early").IsEffectivelyEnabled);
        Assert.False(h.Tray!.CurrentMenu!.Items.OfType<NativeMenuItem>().Single(i => i.Header?.StartsWith("Pause alerts", StringComparison.Ordinal) == true).IsVisible);

        Ui.Click(Labeled(page, "Pause for 1 hour"));
        Assert.NotNull(h.AlertsPaused);
        Assert.StartsWith("Resume (paused to ", Labeled(page, $"Resume (paused to {h.AlertsPaused.Value.ToLocalTime():HH:mm})").Content as string);
        page.Close();
    }

    [AvaloniaFact]
    public void The_rule_dialog_previews_with_a_reading_and_saves_only_a_valid_rule()
    {
        var (_, page, ctx) = AlertsPage();
        var d = new RuleDialog(ctx, null);   // a new rule: long window used at least 80 %
        d.Window.Show();
        Dispatcher();
        Assert.Contains("Add rule", Ui.Texts(d.Window));
        Assert.Null(d.Check!.Alert);   // Claude Code's week is at 66 %
        Assert.Contains("It would not send now.", Ui.Texts(d.Window));

        var value = d.Window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Text == "80");
        value.Text = "60";
        Dispatcher();
        Assert.Equal("Claude Code: alert", d.Check.Alert!.Title);
        Assert.Equal("Weekly 66%.", d.Check.Alert.Text);
        Assert.True(d.Check.Checks[d.Rule.If!.All![0]].Met);

        value.Text = "sixty";   // not a number: no value, so no Save
        Dispatcher();
        Assert.False(Labeled(d.Window, "Save").IsEnabled);
        Assert.Contains("Each condition needs a value: a number, or numbers with commas.", Ui.Texts(d.Window));
        value.Text = "60";
        Dispatcher();
        Assert.True(Labeled(d.Window, "Save").IsEnabled);

        Ui.Click(Labeled(d.Window, "Add group"));   // an AND group gets an OR group
        Dispatcher();
        Assert.Equal(2, d.Rule.If.All.Count);
        Assert.NotNull(d.Rule.If.All[1].Any);
        Assert.Contains("Group · any of these", Ui.Texts(d.Window));
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            d.Window.CaptureRenderedFrame()?.Save(Path.Combine(_out, "feature-rule-dialog.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
        }

        var joiner = d.Window.GetVisualDescendants().OfType<ComboBox>().First(c => c.ItemsSource is string[] { Length: 2 } items && items[0] == "AND");
        joiner.SelectedIndex = 1;   // AND → OR changes the whole group
        Dispatcher();
        Assert.Null(d.Rule.If.All);
        Assert.Equal(2, d.Rule.If.Any!.Count);
        Assert.StartsWith("Reads: When Long window used at least 60% or Long window used at least 80%", Ui.Texts(d.Window).First(t => t.StartsWith("Reads: ", StringComparison.Ordinal)));
        d.Window.Close();
        page.Close();
    }

    [AvaloniaFact]
    public void The_instruction_files_condition_asks_for_a_share_and_previews_with_the_projects()
    {
        var (_, page, ctx) = AlertsPage();
        var project = Path.Combine(Path.GetTempPath(), "proj");
        ctx.S.ContextUses = [new(project, "codex-cli", project, 27_900, 32_768, "bytes")];
        var d = new RuleDialog(ctx, null);
        d.Window.Show();
        Dispatcher();
        var measure = d.Window.GetVisualDescendants().OfType<ComboBox>().First(c => c.ItemsSource is string[] items && items.Contains("instruction files reach"));
        measure.SelectedIndex = Array.IndexOf((string[])measure.ItemsSource!, "instruction files reach");
        Dispatcher();
        Assert.Contains("Reads: When a project's instruction files reach 80% of an app's limit.", VisibleTexts(d.Window));
        Assert.DoesNotContain(Ui.ButtonTexts(d.Window), t => t.EndsWith("Add condition", StringComparison.Ordinal));   // an event stands alone
        Assert.Equal(AlertRuleCheck.InstructionsEvent, d.Rule.Event);
        Assert.Equal(80, d.Rule.Percent);
        Assert.Null(d.Rule.If);
        Assert.DoesNotContain("Once per", VisibleTexts(d.Window));
        Assert.Contains(VisibleTexts(d.Window), t => t.EndsWith(": 27,900 of 32,768 bytes (85%)", StringComparison.Ordinal));
        Assert.True(Labeled(d.Window, "Save").IsEnabled);
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            d.Window.CaptureRenderedFrame()?.Save(Path.Combine(_out, "feature-rule-dialog-instructions.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
        }

        d.Window.GetVisualDescendants().OfType<NumericUpDown>().Single().Value = 90;
        Dispatcher();
        Assert.Equal(90, d.Rule.Percent);
        Assert.Contains("Nothing: no project's instruction files reach this share of an app's limit.", VisibleTexts(d.Window));

        measure = d.Window.GetVisualDescendants().OfType<ComboBox>().First(c => c.ItemsSource is string[] items && items.Contains("instruction files reach"));
        measure.SelectedIndex = 0;   // a measure again: the condition it replaced comes back
        Dispatcher();
        Assert.Null(d.Rule.Event);
        Assert.Equal("used", Assert.Single(d.Rule.If!.Items).Measure);
        Assert.Contains("Once per", VisibleTexts(d.Window));
        d.Window.Close();
        page.Close();
    }

    private static List<string> VisibleTexts(Window w) =>
        [.. w.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text ?? "")];

    [AvaloniaFact]
    public void Send_a_test_shows_the_alert_with_test_in_its_title_and_keeps_no_key()
    {
        var (h, page, ctx) = AlertsPage();
        var d = new RuleDialog(ctx, h.S.Settings.AlertRules.Single(r => r.Id == "reset"));
        d.Window.Show();
        Dispatcher();
        Assert.Contains("Sends when the long window resets: the use it reached, and the next reset.", Ui.Texts(d.Window));
        Ui.Click(Labeled(d.Window, "Send a test"));
        var sent = Assert.Single(_notes.Sent, a => a.Title.EndsWith("(test)", StringComparison.Ordinal));   // the host's own check may have sent the rules' alerts
        Assert.Equal("Claude Code: Limit resets (test)", sent.Title);
        Assert.DoesNotContain(h.S.State.AlertsSent.Keys, k => k.Contains("test", StringComparison.Ordinal));
        d.Window.Close();
        page.Close();
    }
}
