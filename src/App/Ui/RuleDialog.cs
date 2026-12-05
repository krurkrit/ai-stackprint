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
/// Add rule / Edit rule: name, the app it is for, its conditions (<c>RuleDialog.Conditions.cs</c>) or the reset event, hours, once per, note and sound,
/// then the alert it would send with an app's last reading (<c>RuleDialog.Preview.cs</c>). Works on a copy; Save returns it, Cancel returns null.
/// </summary>
internal sealed partial class RuleDialog
{
    private static readonly string[] _kinds = ["Conditions", "The limit resets"];
    private static readonly string[] _hourChoices = ["As all alerts", "Its own hours"];

    private readonly Ctx _x;
    private readonly AlertRule _r;
    private readonly Window _w = new();
    private readonly TextBlock _reads = Txt("", TextSize.Caption, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap);
    private readonly TextBlock _problem = Txt("", TextSize.Small, false, ErrorKey).With(t => t.TextWrapping = TextWrapping.Wrap);
    private readonly Button _save;

    public RuleDialog(Ctx x, AlertRule? rule)
    {
        _x = x;
        _r = rule == null ? NewRule() : AlertRuleCheck.Copy(rule);
        if (_r.Event == null && _r.If is not { IsGroup: true })
        {
            _r.If = new AlertNode { All = _r.If is { } one ? [one] : [NewCondition()] };   // the editor always shows a group at the top
        }

        _save = Btn("Save", () => _w.Close(_r), true).With(b => b.IsDefault = true);
        var form = new Grid { ColumnDefinitions = new($"{Widths.LabelS},*"), ColumnSpacing = Space.L, RowSpacing = Space.M };
        Add(form, "Name", new TextBox { Text = _r.Name, PlaceholderText = "the alert's title after the app's name", MaxLength = 60 }.With(t => t.TextChanged += (_, _) =>
        {
            _r.Name = t.Text?.Trim() ?? "";
            Refresh();
        }));
        Add(form, "For", Row(AppPick(), _previewPick));
        Add(form, "Kind", KindPick());
        Add(form, "", _body);
        Add(form, "Hours", HoursPick());
        Add(form, "Once per", OncePick());
        Add(form, "Note", new TextBox { Text = _r.Note ?? "", PlaceholderText = "shown under the alert's text", MaxLength = AlertRuleCheck.MaxNote }.With(t => t.TextChanged += (_, _) =>
        {
            _r.Note = string.IsNullOrWhiteSpace(t.Text) ? null : t.Text.Trim();
            Refresh();
        }));
        var sound = new ToggleSwitch { IsChecked = _r.Sound, OnContent = null, OffContent = null, MinWidth = 0 };
        sound.IsCheckedChanged += (_, _) => _r.Sound = sound.IsChecked == true;
        Add(form, "Sound", sound);

        var content = new StackPanel { Spacing = Space.L, Children = { form, PreviewPanel(), _problem } };
        var scroll = new ScrollViewer { Content = content, MaxHeight = Math.Max(Heights.ViewerL, x.Owner.ClientSize.Height - Heights.Chart) };
        Dialogs.Chrome(_w, null, rule == null ? "Add rule" : "Edit rule", scroll, Widths.DialogXL, Btn("Cancel", () => _w.Close(null)).With(b => b.IsCancel = true), _save);
        ShowBody();
    }

    /// <summary>The dialog's window (tests drive it without showing it modally).</summary>
    internal Window Window => _w;

    /// <summary>The rule being edited (a copy).</summary>
    internal AlertRule Rule => _r;

    /// <summary>Opens the dialog; the edited copy on Save, null on Cancel.</summary>
    public static Task<AlertRule?> Show(Ctx x, AlertRule? rule) => new RuleDialog(x, rule)._w.ShowDialog<AlertRule?>(x.Owner);

    private static AlertRule NewRule() => new() { Id = "", Name = "", App = AlertRules.AllApps, Once = "long", If = new AlertNode { All = [NewCondition()] } };

    private static AlertNode NewCondition() => new() { Measure = "used", Window = "long", Above = [80] };

    private static void Add(Grid form, string label, Control c)
    {
        form.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var row = form.RowDefinitions.Count - 1;
        var l = Txt(label, TextSize.Small).With(t => t.VerticalAlignment = VerticalAlignment.Center);
        Grid.SetRow(l, row);
        Grid.SetRow(c, row);
        Grid.SetColumn(c, 1);
        form.Children.Add(l);
        form.Children.Add(c);
    }

    /// <summary>"All apps" or one app with live limits on: an "all apps" rule given one app is saved as a copy that replaces it there.</summary>
    private Control AppPick()
    {
        var ids = _x.S.Settings.LimitsEnabled.Append(_r.App).Where(a => a != AlertRules.AllApps).Distinct().ToList();
        var names = ids.Select(_x.AppName).Prepend("All apps").ToArray();
        return AlertHoursPick.Pick(names, _r.App == AlertRules.AllApps ? 0 : ids.IndexOf(_r.App) + 1, i =>
        {
            _r.App = i == 0 ? AlertRules.AllApps : ids[i - 1];
            Refresh();
        });
    }

    private Control KindPick()
    {
        var windows = WindowPick(_r.Window, w =>
        {
            _r.Window = w;
            Refresh();
        });
        windows.IsVisible = _r.Event != null;
        var pick = AlertHoursPick.Pick(_kinds, _r.Event == null ? 0 : 1, i =>
        {
            _r.Event = i == 1 ? AlertRuleCheck.ResetsEvent : null;
            _r.Window = i == 1 ? _r.Window ?? "long" : null;
            _r.If = i == 1 ? null : _r.If ?? new AlertNode { All = [NewCondition()] };
            windows.IsVisible = i == 1;
            ShowBody();
        });
        return Row(pick, windows);
    }

    private Control HoursPick()
    {
        var own = new ContentControl();
        var global = Txt(AlertRuleText.Hours(_x.S.Settings.AlertHours), TextSize.Small, false, Muted);
        void Show()
        {
            own.Content = _r.Hours is { } h ? AlertHoursPick.Build(h, Refresh) : null;
            global.IsVisible = _r.Hours == null;
        }

        var pick = AlertHoursPick.Pick(_hourChoices, _r.Hours == null ? 0 : 1, i =>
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
            "day" => "day",
            "again" => "each time it starts again",
            _ => AlertRuleText.Window(v).ToLowerInvariant()
        }).ToArray();
        return AlertHoursPick.Pick(labels, values.IndexOf(_r.Once), i => _r.Once = values[i]);
    }

    /// <summary>Short and long (each app's own), then the windows the apps with live limits reported.</summary>
    private List<(string Label, string Value)> Windows()
    {
        var names = _x.S.Settings.LimitsEnabled.SelectMany(a => _x.Limits?.Status(a).Data?.Windows.Select(w => w.Name) ?? []).Distinct().Order();
        return [("Short window", "short"), ("Long window", "long"), .. names.Select(n => (n, n))];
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

    /// <summary>The sentence under the conditions, the preview, and Save only while the rule can be saved.</summary>
    private void Refresh()
    {
        _reads.Text = "Reads: " + AlertRuleText.Sentence(_r) + ". One joiner per group: changing AND / OR on a line changes its whole group.";
        var problem = AlertRuleCheck.Problem(_r);
        _problem.Text = problem ?? "";
        _problem.IsVisible = problem != null;
        _save.IsEnabled = problem == null;
        UpdatePreview();
    }
}
