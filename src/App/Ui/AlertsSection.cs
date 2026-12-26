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
            var restore = Btn(T.Get("alerts.restore"), () => _ = Restore(x, Fill));
            var count = Txt(T.Get("alerts.count", ("count", st.AlertRules.Count), ("on", on), ("most", AlertRuleCheck.MaxRules)), TextSize.Description, false, Muted);
            DockPanel.SetDock(restore, Dock.Right);
            rules.Children.Add(new DockPanel { Margin = new Thickness(0, Space.S, 0, 0), Children = { restore, count.With(c => c.VerticalAlignment = VerticalAlignment.Center) } });
            add.IsEnabled = st.AlertRules.Count < AlertRuleCheck.MaxRules;
        }

        add = Btn(T.Get("alerts.addRule"), () => _ = Edit(x, null, Fill), true, "add");
        Fill();
        var rulesCard = Section("alert_rules", T.Get("alerts.rules"), new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Wrap(Txt(T.Get("alerts.rules.about"), TextSize.Description, false, Muted)),
                rules
            }
        }, add);
        TraySettings.Dim(rulesCard, st.AlertsEnabled);
        var alerts = Section("alert_on", T.Get("settings.page.alerts"), new StackPanel
        {
            Spacing = Space.M,
            Children =
            {
                Wrap(Txt(T.Get("alerts.about"), TextSize.Description, false, Muted)),
                TraySettings.Switch(T.Get("alerts.send"), st.AlertsEnabled, on =>
                {
                    st.AlertsEnabled = on;
                    Save();
                    TraySettings.Dim(rulesCard, on);
                }),
                Row(Txt(T.Get("alerts.hours"), TextSize.Description), AlertHoursPick.Build(st.AlertHours, Save)),
                Wrap(Txt(T.Get("alerts.hours.note"), TextSize.Description, false, Muted))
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
        string Label() => h.AlertsPaused is { } until ? T.Get("alerts.resume", ("time", until.ToLocalTime().ToString("HH:mm"))) : T.Get("alerts.pause");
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
        text.Children.Add(Txt(r.Name.Length > 0 ? r.Name : T.Get("alerts.rule"), TextSize.Body, true));
        text.Children.Add(Wrap(Txt(Unbroken(T.Get(Phrase.Dots(AlertRuleText.Sentence(r), r.Hours is { } h ? AlertRuleText.Hours(h) : null))), TextSize.Description)));
        if (r.Overrides is { } o && st.AlertRules.FirstOrDefault(a => a.Id == o) is { } replaced)
        {
            text.Children.Add(Wrap(Txt(T.Get("alerts.rule.replaces", ("rule", Name(replaced)), ("app", x.AppName(r.App))), TextSize.Description, false, Muted)));
        }

        if (!string.IsNullOrWhiteSpace(r.Note))
        {
            text.Children.Add(Wrap(Txt(T.Get("alerts.rule.note", ("note", r.Note)), TextSize.Description, false, Muted)));
        }

        var scope = Chip(r.App == AlertRules.AllApps ? T.Get("alerts.allApps") : x.AppName(r.App));
        var tags = AlertRuleCheck.DefaultIds.Contains(r.Id) ? Row(scope, Chip(T.Get("alerts.rule.default"))) : Row(scope);

        var edit = IconBtn("edit", T.Get("alerts.editRule"), () => _ = Edit(x, r, fill));
        var delete = IconBtn("delete", T.Get("alerts.rule.delete"), () => _ = Delete(x, r, fill));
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

    private static string Name(AlertRule r) => r.Name.Length > 0 ? r.Name : T.Get("alerts.rule");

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
        var more = copies > 0 ? " " + T.Get("alerts.delete.copies", ("count", copies)) : "";
        if (await Dialogs.Confirm(x.Owner, T.Get("alerts.delete.title"), T.Get("alerts.delete.text", ("rule", Name(r))) + more, T.Get("alerts.delete"), danger: true))
        {
            x.S.Settings.AlertRules.Remove(r);
            SettingsStore.Save(x.S.Settings);
            fill();
        }
    }

    private static async Task Restore(Ctx x, Action fill)
    {
        if (await Dialogs.Confirm(x.Owner, T.Get("alerts.restore.title"), T.Get("alerts.restore.text"), T.Get("alerts.restore.button"), danger: true))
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
