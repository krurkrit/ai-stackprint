// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>"Alert me…" on the Plan &amp; limits card: the rule dialog as Add rule, filled in for the app and its shortest window (<see cref="AlertRuleCheck.ForApp"/>).</summary>
internal static partial class LimitsView
{
    /// <summary>The button, on an app's own card while its live limits are on; null otherwise (an extra account waits for rules per account).</summary>
    private static Button? AlertMe(Ctx x, AppDefinition d)
    {
        if (!x.S.Settings.LimitsEnabled.Contains(d.Id))
        {
            return null;
        }

        var b = Btn(T.Get("limits.alert"), () => Fire.Forget(AlertMeAsync(x, d)), false, "alert_on").With(b => b.MinHeight = Sizes.CompactControl);
        var n = AlertRules.Applicable(x.S.Settings.AlertRules, d.Id).Count(r => r.Event is not (AlertRuleCheck.SpendEvent or AlertRuleCheck.InstructionsEvent));
        ToolTip.SetTip(b, T.Get("limits.alert.tip", ("app", d.Name), ("count", n)));
        return b;
    }

    private static async Task AlertMeAsync(Ctx x, AppDefinition d)
    {
        var rules = x.S.Settings.AlertRules;
        if (rules.Count >= AlertRuleCheck.MaxRules)
        {
            await Dialogs.Message(x.Owner, T.Get("limits.alert.full"), T.Get("limits.alert.full.text", ("count", AlertRuleCheck.MaxRules)));
            return;
        }

        var windows = x.Limits.Status(d.Id).Data?.Windows.Select(w => w.Name) ?? [];
        if (await RuleDialog.Show(x, AlertRuleCheck.ForApp(d.Id, windows), draft: true) is { } saved)
        {
            AlertRuleCheck.Put(rules, null, saved);
            SettingsStore.Save(x.S.Settings);
            x.Host?.Apply();
            x.Host?.CheckSpend();
            Toast.Show(T.Get("limits.alert.added", ("alert", saved.Name.Length > 0 ? saved.Name : T.Get(AlertRuleText.Sentence(saved)))), "alert_on");
            x.Refresh();
        }
    }
}
