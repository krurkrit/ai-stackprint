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

/// <summary>"Alert me…" on the Plan &amp; limits card, and the "needs sign-in" event: the dialog, its preview and the alert's Open button.</summary>
public sealed partial class TrayWidgetTests
{
    [AvaloniaFact]
    public void The_limits_card_has_Alert_me_while_live_limits_are_on()
    {
        var (h, page, ctx) = AlertsPage();
        var card = Ui.Show(LimitsView.Card(ctx, h.S.Def("claude-code")!));
        var alert = Labeled(card, "Alert me…");
        Assert.Equal("Add an alert for Claude Code (4 rules apply now)", ToolTip.GetTip(alert));

        h.S.Settings.LimitsEnabled = ["codex-cli"];
        Assert.DoesNotContain("Alert me…", Ui.ButtonTexts(Ui.Show(LimitsView.Card(ctx, h.S.Def("claude-code")!))));
        page.Close();
    }

    [AvaloniaFact]
    public void Alert_me_opens_Add_rule_filled_in_for_the_app_and_lists_the_rules_already_on()
    {
        var (h, page, ctx) = AlertsPage();
        var d = new RuleDialog(ctx, AlertRuleCheck.ForApp("claude-code", ["5-hour", "Weekly"]), draft: true);
        d.Window.Show();
        Dispatcher();
        var texts = Ui.Texts(d.Window);

        Assert.Contains("Add rule", texts);
        Assert.Contains(texts, t => t.StartsWith("Already on for Claude Code: Short window nearly full, Runs out early, Usage left, Limit resets", StringComparison.Ordinal));
        Assert.Null(d.Check!.Alert);   // 5-hour at 75 %
        Assert.Equal(("claude-code", "5-hour"), (d.Rule.App, d.Rule.Once));
        Ui.Click(Labeled(d.Window, "Save"));
        Dispatcher();
        AlertRuleCheck.Put(h.S.Settings.AlertRules, null, d.Rule);
        Assert.Equal("claude-code", h.S.Settings.AlertRules[^1].App);
        Assert.NotEqual("", h.S.Settings.AlertRules[^1].Id);
        page.Close();
    }

    [AvaloniaFact]
    public void The_sign_in_event_previews_its_alert_and_hides_Once_per()
    {
        var (_, page, ctx) = AlertsPage();
        var d = new RuleDialog(ctx, new AlertRule { Id = "si", Name = "", App = "codex-cli", Once = "long", Event = AlertRuleCheck.SignInEvent });
        d.Window.Show();
        Dispatcher();
        var texts = VisibleTexts(d.Window);

        Assert.Contains("needs sign-in", d.Window.GetVisualDescendants().OfType<ComboBox>().SelectMany(c => c.ItemsSource as string[] ?? []));
        Assert.Contains("If Codex CLI's saved sign-in expires", texts);
        Assert.Contains("Codex CLI: sign in again", texts);
        Assert.Contains("The saved sign-in for Codex CLI expired. Live limits are paused until you sign in.", texts);
        Assert.DoesNotContain("Once per", texts);
        Assert.Contains("Reads: When it needs sign-in again.", texts);
        Assert.True(Labeled(d.Window, "Save").IsEnabled);
        d.Window.Close();
        page.Close();
    }

    [AvaloniaFact]
    public void A_sign_in_alert_has_an_Open_button_in_the_toast_and_the_popup()
    {
        var a = SignInAlerts.Make(new AlertRule { Id = "si", Name = "", App = "*" }, "codex-cli", "Codex", LimitState.Expired, "k");

        var xml = Notifier.WindowsToast.Xml(a);
        Assert.Contains("<action content=\"Open Codex\" activationType=\"protocol\" arguments=\"aistackprint:open/Usage:codex-cli\"/>", xml);
        Assert.Contains("arguments=\"aistackprint:pause\"", xml);

        var said = new List<string>();
        var body = Ui.Show(AlertPopup.Body(a, said.Add));
        Ui.Click(Labeled(body, "Open Codex"));
        Assert.Equal(["show Usage:codex-cli"], said);
    }
}
