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
    private static readonly string[] _kinds = ["Conditions", "The limit resets", "Instruction files near the limit"];
    private static readonly string?[] _events = [null, AlertRuleCheck.ResetsEvent, AlertRuleCheck.InstructionsEvent];
    private static readonly string[] _hourChoices = ["As all alerts", "Its own hours"];

    private readonly Ctx _x;
    private readonly AlertRule _r;
    private readonly Window _w = new();
    private readonly TextBlock _reads = Txt("", TextSize.Caption, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap);
    private readonly TextBlock _problem = Txt("", TextSize.Small, false, ErrorKey).With(t => t.TextWrapping = TextWrapping.Wrap);
    private readonly Button _save;
    private readonly List<Control> _onceRow = [];
    private readonly TextBlock? _bodyLabel;
    private Action _showKind = () => { };

    public RuleDialog(Ctx x, AlertRule? rule)
    {
        _x = x;
        _r = rule == null ? NewRule() : AlertRuleCheck.Copy(rule);
        if (_r.Event == null && _r.If is not { IsGroup: true })
        {
            _r.If = new AlertNode { All = _r.If is { } one ? [one] : [NewCondition()] };   // the editor always shows a group at the top
        }

        _save = Btn("Save", () => _w.Close(_r), true).With(b => b.IsDefault = true);
        var form = new Grid { ColumnDefinitions = new($"{Widths.LabelS},*"), ColumnSpacing = Space.L };   // no RowSpacing: a hidden row would keep its gap
        Add(form, "Name", new TextBox { Text = _r.Name, PlaceholderText = "the alert's title after the app's name", MaxLength = 60 }.With(t => t.TextChanged += (_, _) =>
        {
            _r.Name = t.Text?.Trim() ?? "";
            Refresh();
        }));
        Add(form, "For", Row(AppPick(), _previewPick));
        Add(form, "Kind", KindPick());
        _bodyLabel = Add(form, "", _body);
        Add(form, "Hours", HoursPick());
        var once = OncePick();
        _onceRow.AddRange([Add(form, "Once per", once), once]);
        _showKind();   // the Once per row comes after the kind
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

    private static TextBlock Add(Grid form, string label, Control c)
    {
        form.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var row = form.RowDefinitions.Count - 1;
        var l = Txt(label, TextSize.Small).With(t => t.VerticalAlignment = VerticalAlignment.Center);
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

    /// <summary>
    /// "All apps" or one app with live limits on or used by a project (for instruction files): an "all apps" rule given one app is saved as a copy that
    /// replaces it there.
    /// </summary>
    private Control AppPick()
    {
        var ids = _x.S.Settings.LimitsEnabled.Concat(_x.S.ContextUses.Select(u => u.AppId)).Append(_r.App).Where(a => a != AlertRules.AllApps).Distinct().ToList();
        var names = ids.Select(_x.AppName).Prepend("All apps").ToArray();
        return AlertHoursPick.Pick(names, _r.App == AlertRules.AllApps ? 0 : ids.IndexOf(_r.App) + 1, i =>
        {
            _r.App = i == 0 ? AlertRules.AllApps : ids[i - 1];
            Refresh();
        });
    }

    /// <summary>Conditions (the editor below), the limit resets (and which window), or instruction files near the limit (and at what share).</summary>
    private Control KindPick()
    {
        var windows = WindowPick(_r.Window, w =>
        {
            _r.Window = w;
            Refresh();
        });
        var percent = PercentPick();
        void Show()
        {
            windows.IsVisible = _r.Event == AlertRuleCheck.ResetsEvent;
            percent.IsVisible = _r.Event == AlertRuleCheck.InstructionsEvent;
            foreach (var c in _onceRow)
            {
                c.IsVisible = _r.Event != AlertRuleCheck.InstructionsEvent;   // it alerts once per level and re-arms when the files shrink
            }
        }

        var pick = AlertHoursPick.Pick(_kinds, Math.Max(0, Array.IndexOf(_events, _r.Event)), i =>
        {
            _r.Event = _events[i];
            _r.Window = _r.Event == AlertRuleCheck.ResetsEvent ? _r.Window ?? "long" : null;
            _r.Percent = _r.Event == AlertRuleCheck.InstructionsEvent ? _r.Percent ?? AlertRuleCheck.DefaultPercent : null;
            _r.If = _r.Event == null ? _r.If ?? new AlertNode { All = [NewCondition()] } : null;
            Show();
            ShowBody();
        });
        _showKind = Show;
        Show();
        return Row(pick, windows, percent);
    }

    /// <summary>"at [− 80 +] % of the limit": the share of an app's limit the instruction files reach.</summary>
    private Control PercentPick()
    {
        var box = Stepper(new NumericUpDown
        {
            Minimum = 1,
            Maximum = 100,
            Increment = 5,
            FormatString = "0",
            Value = _r.Percent ?? AlertRuleCheck.DefaultPercent
        }, "100");
        box.ValueChanged += (_, e) =>
        {
            if (e.NewValue is { } v)
            {
                _r.Percent = (int)Math.Clamp(Math.Round(v), 1, 100);
                Refresh();
            }
        };
        return Row(Txt("at", TextSize.Small).With(t => t.VerticalAlignment = VerticalAlignment.Center), box,
            Txt("% of the limit", TextSize.Small).With(t => t.VerticalAlignment = VerticalAlignment.Center));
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
