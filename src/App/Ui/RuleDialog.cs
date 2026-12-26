// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Add rule / Edit rule: name, the app it is for, its conditions (<c>RuleDialog.Conditions.cs</c>) or an event (<c>RuleDialog.Events.cs</c>), hours, once per, note and sound,
/// then the alert it would send with an app's last reading (<c>RuleDialog.Preview.cs</c>). Works on a copy; Save returns it, Cancel returns null.
/// </summary>
internal sealed partial class RuleDialog
{
    private static string[] HourChoices => [T.Get("rule.hours.all"), T.Get("rule.hours.own")];

    private readonly Ctx _x;
    private readonly AlertRule _r;
    private readonly Window _w = new();
    private readonly TextBlock _reads = Txt("", TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap);
    private readonly TextBlock _problem = Txt("", TextSize.Description, false, ErrorKey).With(t => t.TextWrapping = TextWrapping.Wrap);
    private readonly Button _save;
    private readonly List<Control> _onceRow = [];
    private readonly ContentControl _apps = new();
    private readonly TextBlock _already = Txt("", TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap);

    /// <param name="draft">A rule filled in elsewhere ("Alert me…" on a limits card) that is not saved yet: the dialog is Add rule.</param>
    public RuleDialog(Ctx x, AlertRule? rule, bool draft = false)
    {
        _x = x;
        _r = rule == null ? NewRule() : AlertRuleCheck.Copy(rule);
        if (_r.Event == null && _r.If is not { IsGroup: true })
        {
            _r.If = new AlertNode { All = _r.If is { } one ? [one] : [NewCondition()] };   // the editor always shows a group at the top
        }

        _save = Btn(T.Get("common.save"), () => _w.Close(_r), true).With(b => b.IsDefault = true);
        var form = new Grid { ColumnDefinitions = new($"{Widths.LabelXS},*"), ColumnSpacing = Space.L };   // no RowSpacing: a hidden row would keep its gap
        Add(form, T.Get("rule.name"), new TextBox { Text = _r.Name, PlaceholderText = T.Get("rule.name.hint"), MaxLength = 60 }.With(t => t.TextChanged += (_, _) =>
        {
            _r.Name = t.Text?.Trim() ?? "";
            Refresh();
        }));
        ShowApps();
        Add(form, T.Get("rule.app"), Row(_apps, _previewPick));
        Add(form, "", _already);
        Add(form, "", _body);
        Grid.SetColumn(_body, 0);
        Grid.SetColumnSpan(_body, 2);   // each line's "When", AND or OR stands in the label column
        Add(form, T.Get("rule.hours"), HoursPick());
        var once = OncePick();
        _onceRow.AddRange([Add(form, T.Get("rule.once"), once), once]);
        Add(form, T.Get("rule.note"), new TextBox { Text = _r.Note ?? "", PlaceholderText = T.Get("rule.note.hint"), MaxLength = AlertRuleCheck.MaxNote }.With(t => t.TextChanged += (_, _) =>
        {
            _r.Note = string.IsNullOrWhiteSpace(t.Text) ? null : t.Text.Trim();
            Refresh();
        }));
        var sound = new ToggleSwitch { IsChecked = _r.Sound, OnContent = null, OffContent = null, MinWidth = 0 };
        sound.IsCheckedChanged += (_, _) => _r.Sound = sound.IsChecked == true;
        Add(form, T.Get("rule.sound"), sound);

        var content = new StackPanel { Spacing = Space.L, Children = { form, PreviewPanel(), _problem } };
        var scroll = new ScrollViewer { Content = content, MaxHeight = Math.Max(Heights.ViewerL, x.Owner.ClientSize.Height - Heights.Chart) };
        Dialogs.Chrome(_w, null, rule == null || draft ? T.Get("alerts.addRule") : T.Get("alerts.editRule"), scroll, Widths.DialogXXL, Btn(T.Get("common.cancel"), () => _w.Close(null)).With(b => b.IsCancel = true), _save);
        ShowBody();
    }

    /// <summary>The dialog's window (tests drive it without showing it modally).</summary>
    internal Window Window => _w;

    /// <summary>The rule being edited (a copy).</summary>
    internal AlertRule Rule => _r;

    /// <summary>Opens the dialog; the edited copy on Save, null on Cancel.</summary>
    public static Task<AlertRule?> Show(Ctx x, AlertRule? rule, bool draft = false) => new RuleDialog(x, rule, draft)._w.ShowDialog<AlertRule?>(x.Owner);

    private static AlertRule NewRule() => new() { Id = "", Name = "", App = AlertRules.AllApps, Once = "long", If = new AlertNode { All = [NewCondition()] } };

    private static AlertNode NewCondition() => new() { Measure = "used", Window = "long", Above = [80] };

    private static TextBlock Add(Grid form, string label, Control c)
    {
        form.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var row = form.RowDefinitions.Count - 1;
        var l = Txt(label, TextSize.Description).With(t => t.VerticalAlignment = VerticalAlignment.Center);
        if (row > 0)
        {
            l.Margin = c.Margin = new Avalonia.Thickness(0, Space.M, 0, 0);   // the gap above a row goes with it when the row is hidden
        }

        Grid.SetRow(l, row);
        Grid.SetRow(c, row);
        Grid.SetColumn(c, 1);
        form.Children.Add(l);
        form.Children.Add(c);
        return l;
    }

    /// <summary>The apps offered depend on the event.</summary>
    private void ShowApps() => _apps.Content = AppPick();

    /// <summary>
    /// "All apps" or one app with live limits on or used by a project (for instruction files): an "all apps" rule given one app is saved as a copy that
    /// replaces it there. For spend: the installed apps whose logs have usage.
    /// </summary>
    private Control AppPick()
    {
        var offered = _r.Event == AlertRuleCheck.SpendEvent
            ? _x.S.Defs.Concat(_x.S.Accounts).Where(d => UsageStats.Supports(d) && _x.S.Apps.Any(a => a.Id == (d.AccountOf ?? d.Id) && a.Installed)).Select(d => d.Id)
            : _x.S.Settings.LimitsEnabled.Concat(_x.S.ContextUses.Select(u => u.AppId));
        var ids = offered.Append(_r.App).Where(a => a != AlertRules.AllApps).Distinct().ToList();
        var names = ids.Select(_x.AppName).Prepend(T.Get("alerts.allApps")).ToArray();
        return AlertHoursPick.Pick(names, _r.App == AlertRules.AllApps ? 0 : ids.IndexOf(_r.App) + 1, i =>
        {
            _r.App = i == 0 ? AlertRules.AllApps : ids[i - 1];
            Refresh();
        });
    }

    private Control HoursPick()
    {
        var own = new ContentControl();
        var global = Txt(T.Get(AlertRuleText.Hours(_x.S.Settings.AlertHours)), TextSize.Description, false, Muted);
        void Show()
        {
            own.Content = _r.Hours is { } h ? AlertHoursPick.Build(h, Refresh) : null;
            global.IsVisible = _r.Hours == null;
        }

        var pick = AlertHoursPick.Pick(HourChoices, _r.Hours == null ? 0 : 1, i =>
        {
            var g = _x.S.Settings.AlertHours;
            _r.Hours = i == 0 ? null : _r.Hours ?? new AlertHours { Mode = g.Mode == "always" ? "not" : g.Mode, From = g.From, To = g.To, Days = [.. g.Days] };
            Show();
            Refresh();
        });
        Show();
        return new StackPanel { Spacing = Space.S, Children = { Row(pick, global), own } };
    }

    /// <summary>What re-arms the rule: a window's reset, the day, or "each time it starts again" (false for 30 minutes first).</summary>
    private Control OncePick()
    {
        var values = Windows().Select(w => w.Value).Append("day").Append("again").ToList();
        if (!values.Contains(_r.Once))
        {
            values.Insert(0, _r.Once);
        }

        var labels = values.Select(v => v switch
        {
            "day" => T.Get("rule.once.day"),
            "again" => T.Get("rule.once.again"),
            _ => T.Get(AlertRuleText.WindowInText(v))
        }).ToArray();
        return AlertHoursPick.Pick(labels, values.IndexOf(_r.Once), i => _r.Once = values[i]);
    }

    /// <summary>Short and long (each app's own), then the windows the apps with live limits reported.</summary>
    private List<(string Label, string Value)> Windows()
    {
        var names = _x.S.Settings.LimitsEnabled.SelectMany(a => _x.Limits?.Status(a).Data?.Windows.Select(w => w.Name) ?? []).Distinct().Order();
        return [(T.Get("rule.window.short"), "short"), (T.Get("rule.window.long"), "long"), .. names.Select(n => (LimitNames.Window(n), n))];
    }

    private ComboBox WindowPick(string? current, Action<string> picked)
    {
        var options = Windows();
        var value = current ?? "long";
        if (!options.Any(o => o.Value == value))
        {
            options.Add((value, value));
        }

        return AlertHoursPick.Pick([.. options.Select(o => o.Label)], options.FindIndex(o => o.Value == value), i => picked(options[i].Value));
    }

    /// <summary>For one app, the rules already on for it (limit rules, not this one), so one the defaults already send is not added twice.</summary>
    private void ShowAlready()
    {
        var on = _r.App == AlertRules.AllApps || _r.Event is AlertRuleCheck.SpendEvent or AlertRuleCheck.InstructionsEvent
            ? []
            : AlertRules.Applicable(_x.S.Settings.AlertRules, _r.App)
                .Where(r => r.Id != _r.Id && r.Id != _r.Overrides && r.Event is not (AlertRuleCheck.SpendEvent or AlertRuleCheck.InstructionsEvent))
                .Select(r => r.Name.Length > 0 ? r.Name : T.Get(AlertRuleText.Sentence(r))).ToList();
        _already.Text = on.Count == 0 ? "" : T.Get("rule.already", ("app", _x.AppName(_r.App)), ("rules", string.Join(", ", on)));
        _already.IsVisible = on.Count > 0;
    }

    /// <summary>The sentence under the conditions, the preview, and Save only while the rule can be saved.</summary>
    private void Refresh()
    {
        _reads.Text = T.Get("rule.reads", ("rule", AlertRuleText.Sentence(_r))) + (_r.If != null ? " " + T.Get("rule.reads.joiner") : "");
        var problem = AlertRuleCheck.Problem(_r);
        _problem.Text = T.Said(problem);
        _problem.IsVisible = problem != null;
        _save.IsEnabled = problem == null;
        ShowAlready();
        UpdatePreview();
    }
}
