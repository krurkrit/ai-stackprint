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

/// <summary>The "spend reaches" event in the rule dialog.</summary>
public sealed partial class TrayWidgetTests
{
    [AvaloniaFact]
    public void A_spend_rule_opens_with_its_amount_and_no_once_per()
    {
        var (_, _, ctx) = AlertsPage();
        var rule = new AlertRule { Id = "r1", Event = AlertRuleCheck.SpendEvent, Window = "month", Amount = 50 };
        var dialog = new RuleDialog(ctx, rule);
        dialog.Window.Show();
        Dispatcher();
        var texts = Ui.Texts(dialog.Window);
        Assert.Contains("per", texts);
        Assert.Contains("Reads: When the estimated cost of all apps together this month reaches $50.", texts);
        Assert.DoesNotContain(dialog.Window.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Once per" && t.IsEffectivelyVisible);
        dialog.Window.Close();
    }
}
