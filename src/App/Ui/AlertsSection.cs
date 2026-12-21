// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Settings › Alerts: the Alerts card (Send alerts, Pause, active hours) and the Rules card (a row per rule: switch, name, the rule in words, Edit,
/// Delete; Add rule; Restore the default rules). Rules are edited in <see cref="RuleDialog"/>.
/// </summary>
internal static class AlertsSection
{
    public static Control Build(Ctx x)
    {
        var st = x.S.Settings;
        void Save()
        {
            SettingsStore.Save(st);
            x.Host?.Apply();
        }

        var rules = new StackPanel { Spacing = Space.M };
        Button add = null!;
        void Fill()
        {
            rules.Children.Clear();
            foreach (var r in st.AlertRules)
            {
                var row = RuleRow(x, r, Save, Fill);
                rules.Children.Add(rules.Children.Count == 0 ? row
                    : new Border { BorderThickness = new Thickness(0, Stroke.Thin, 0, 0), Padding = new Thickness(0, Space.M, 0, 0), Child = row }
                        .Themed(Border.BorderBrushProperty, BorderKey));   // a line between rules, as between table rows
            }

            var on = st.AlertRules.Count(r => r.On);
            var restore = Btn("Restore the default rules…", () => _ = Restore(x, Fill));
            var count = Txt($"{st.AlertRules.Count} rules · {on} on · {AlertRuleCheck.MaxRules} at most", TextSize.Description, false, Muted);
            DockPanel.SetDock(restore, Dock.Right);
            rules.Children.Add(new DockPanel { Margin = new Thickness(0, Space.S, 0, 0), Children = { restore, count.With(c => c.VerticalAlignment = VerticalAlignment.Center) } });
            add.IsEnabled = st.AlertRules.Count < AlertRuleCheck.MaxRules;
        }

        add = Btn("Add rule", () => _ = Edit(x, null, Fill), true, "add");
        Fill();
        var rulesCard = Section("alert_rules", "Rules", new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Wrap(Txt("Alerts once per window. Pace rules need a known limit length and reset (e.g. Claude Code, Codex CLI).", TextSize.Description, false, Muted)),
                rules
            }
        }, add);
        TraySettings.Dim(rulesCard, st.AlertsEnabled);
        var alerts = Section("alert_on", "Alerts", new StackPanel
        {
            Spacing = Space.M,
            Children =
            {
                Wrap(Txt("Local notifications only. Needs the tray or an open window. Follows Do Not Disturb.", TextSize.Description, false, Muted)),
                TraySettings.Switch("Send alerts", st.AlertsEnabled, on =>
                {
                    st.AlertsEnabled = on;
                    Save();
                    TraySettings.Dim(rulesCard, on);
                }),
                Row(Txt("Active hours", TextSize.Description), AlertHoursPick.Build(st.AlertHours, Save)),
                Wrap(Txt("Alerts due outside these hours are skipped, not sent later. Rules can set their own hours.", TextSize.Description, false, Muted))
            }
        }, PauseButton(x));
        return new StackPanel { Spacing = Space.XL, Children = { alerts, rulesCard } };
    }

    /// <summary>"Pause for 1 hour", or "Resume (paused to HH:mm)" while paused; none without the app host (tests of the page alone).</summary>
    private static Control PauseButton(Ctx x)
    {
        if (x.Host is not { } h)
        {
            return new Panel();
        }

        Button? b = null;
        string Label() => h.AlertsPaused is { } until ? $"Resume (paused to {until.ToLocalTime():HH:mm})" : "Pause for 1 hour";
        b = Btn(Label(), () =>
        {
            h.PauseAlerts(h.AlertsPaused == null);
            b!.Content = Label();
        });
        return b;
    }

    private static Control RuleRow(Ctx x, AlertRule r, Action save, Action fill)
    {
        var st = x.S.Settings;
        var sw = new ToggleSwitch { IsChecked = r.On, OnContent = null, OffContent = null, MinWidth = 0 };
        sw.IsCheckedChanged += (_, _) =>
        {
            r.On = sw.IsChecked == true;
            save();
            fill();
        };
        var text = new StackPanel { Spacing = Space.XXS };
        text.Children.Add(Txt(r.Name.Length > 0 ? r.Name : "Rule", TextSize.Body, true));
        text.Children.Add(Wrap(Txt(Unbroken(AlertRuleText.Sentence(r) + (r.Hours is { } h ? $" · {AlertRuleText.Hours(h)}" : "")), TextSize.Description)));
        if (r.Overrides is { } o && st.AlertRules.FirstOrDefault(a => a.Id == o) is { } replaced)
        {
            text.Children.Add(Wrap(Txt($"Replaces \"{Name(replaced)}\" for {x.AppName(r.App)}", TextSize.Description, false, Muted)));
        }

        if (!string.IsNullOrWhiteSpace(r.Note))
        {
            text.Children.Add(Wrap(Txt($"Note: \"{r.Note}\"", TextSize.Description, false, Muted)));
        }

        var scope = Chip(r.App == AlertRules.AllApps ? "All apps" : x.AppName(r.App));
        var tags = AlertRuleCheck.DefaultIds.Contains(r.Id) ? Row(scope, Chip("Default")) : Row(scope);

        var edit = IconBtn("edit", "Edit rule", () => _ = Edit(x, r, fill));
        var delete = IconBtn("delete", "Delete rule", () => _ = Delete(x, r, fill));
        var grid = new Grid { ColumnDefinitions = new("Auto,*,Auto,Auto,Auto"), ColumnSpacing = Space.M };
        Control[] cells = [sw, text, tags, edit, delete];
        for (var i = 0; i < cells.Length; i++)
        {
            cells[i].VerticalAlignment = VerticalAlignment.Center;   // switch, text, tags and icons share the row's middle
            Grid.SetColumn(cells[i], i);
            grid.Children.Add(cells[i]);
        }

        return grid;
    }

    private static string Name(AlertRule r) => r.Name.Length > 0 ? r.Name : "Rule";

    private static async Task Edit(Ctx x, AlertRule? r, Action fill)
    {
        if (await RuleDialog.Show(x, r) is { } saved)
        {
            AlertRuleCheck.Put(x.S.Settings.AlertRules, r, saved);
            SettingsStore.Save(x.S.Settings);
            x.Host?.Apply();
            x.Host?.CheckSpend();
            fill();
        }
    }

    private static async Task Delete(Ctx x, AlertRule r, Action fill)
    {
        var copies = x.S.Settings.AlertRules.Count(c => c.Overrides == r.Id);
        var more = copies > 0 ? $" Its {copies} app {(copies == 1 ? "copy stays" : "copies stay")}, as rules of their own." : "";
        if (await Dialogs.Confirm(x.Owner, "Delete rule", $"Delete \"{Name(r)}\"? It sends no more alerts.{more}", "Delete", danger: true))
        {
            x.S.Settings.AlertRules.Remove(r);
            SettingsStore.Save(x.S.Settings);
            fill();
        }
    }

    private static async Task Restore(Ctx x, Action fill)
    {
        if (await Dialogs.Confirm(x.Owner, "Restore the default rules", "Replace every rule with the four default rules? Rules you added or changed are removed.", "Restore", danger: true))
        {
            x.S.Settings.AlertRules = SettingsStore.Defaults().AlertRules;
            SettingsStore.Save(x.S.Settings);
            fill();
        }
    }

    private static TextBlock Wrap(TextBlock t)
    {
        t.TextWrapping = TextWrapping.Wrap;
        return t;
    }

    /// <summary>A number stays on one line with its unit: "1 h" never leaves the "h" alone on the next line.</summary>
    private static string Unbroken(string sentence) => Regex.Replace(sentence, @"(\d) (h|min)\b", "$1\u00a0$2", RegexOptions.None, TimeSpan.FromSeconds(1));
}
