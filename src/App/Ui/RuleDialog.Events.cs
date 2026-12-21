// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The events as conditions: the measure picker of a rule's only line also offers "resets" (a window's reset), "needs sign-in" (live limits stop for a sign-in), "instruction files reach"
/// (a share of an app's limit) and "spend reaches" (the estimated cost of a day or month). An event stands alone, so its line has no Add condition, Add group or ×; picking a measure again brings back the
/// conditions it replaced.
/// </summary>
internal sealed partial class RuleDialog
{
    private static readonly string[] _eventLabels = ["resets", "needs sign-in", "instruction files reach", "spend reaches"];
    private static readonly string[] _eventIds = [AlertRuleCheck.ResetsEvent, AlertRuleCheck.SignInEvent, AlertRuleCheck.InstructionsEvent, AlertRuleCheck.SpendEvent];
    private static readonly string[] _periods = [SpendAlerts.Day, SpendAlerts.Month];

    private AlertNode? _kept;   // the conditions an event replaced, back when a measure is picked again

    /// <summary>The measures, then the events when the line is the rule's only one.</summary>
    private ComboBox MeasurePick(AlertNode? n, bool events)
    {
        var measures = AlertMeasures.All;
        var labels = measures.Select(m => m.Label).Concat(events ? _eventLabels : []).ToArray();
        var current = _r.Event != null ? measures.Length + Array.IndexOf(_eventIds, _r.Event) : Array.IndexOf(measures, AlertMeasures.Find(n?.Measure));
        return AlertHoursPick.Pick(labels, current, i =>
        {
            if (i >= measures.Length)
            {
                Change(() => ToEvent(_eventIds[i - measures.Length]));
            }
            else if (_r.Event != null)
            {
                Change(() => FromEvent(measures[i]));
            }
            else
            {
                Change(() => Measure(n!, measures[i]));
            }
        });
    }

    private void ToEvent(string id)
    {
        _kept = _r.If ?? _kept;
        _r.If = null;
        _r.Event = id;
        var window = _periods.Contains(_r.Window) ? null : _r.Window;
        _r.Window = id switch
        {
            AlertRuleCheck.ResetsEvent => window ?? _kept?.Items.FirstOrDefault()?.Window ?? "long",
            AlertRuleCheck.SpendEvent => SpendAlerts.Day,
            _ => null
        };
        _r.Amount = id == AlertRuleCheck.SpendEvent ? _r.Amount ?? AlertRuleCheck.DefaultAmount : null;
        _r.Project = id == AlertRuleCheck.SpendEvent ? _r.Project : null;
        _r.Percent = id == AlertRuleCheck.InstructionsEvent ? _r.Percent ?? AlertRuleCheck.DefaultPercent : null;
        ShowOnce();
        ShowApps();
    }

    private void FromEvent(IAlertMeasure m)
    {
        var window = _periods.Contains(_r.Window) ? null : _r.Window;
        _r.Amount = null;
        _r.Project = null;
        _r.Event = null;
        _r.Window = null;
        _r.Percent = null;
        if (_kept is { Items: [{ IsGroup: false } only] } kept)
        {
            Measure(only, m);
            _r.If = kept;
        }
        else if (_kept != null)
        {
            _r.If = _kept;
        }
        else
        {
            var n = NewCondition();
            n.Window = window ?? n.Window;
            Measure(n, m);
            _r.If = new AlertNode { All = [n] };
        }

        _kept = null;
        ShowOnce();
        ShowApps();
    }

    /// <summary>"When [Long window] [resets]", "When the app [needs sign-in]", "When [instruction files reach] [− 80 +] % of an app's limit" or "When [spend reaches] $ [− 20 +] per [day]", and why it stands alone.</summary>
    private Control EventBody()
    {
        var fields = new WrapPanel { ItemSpacing = Space.S, LineSpacing = Space.S };
        if (_r.Event == AlertRuleCheck.ResetsEvent)
        {
            fields.Children.Add(WindowPick(_r.Window, w => Value(() => _r.Window = w)));
        }

        if (_r.Event == AlertRuleCheck.SignInEvent)
        {
            fields.Children.Add(Txt("the app", TextSize.Description).With(t => t.VerticalAlignment = VerticalAlignment.Center));
        }

        fields.Children.Add(MeasurePick(null, true));
        if (_r.Event == AlertRuleCheck.InstructionsEvent)
        {
            fields.Children.Add(PercentPick());
        }
        else if (_r.Event == AlertRuleCheck.SpendEvent)
        {
            fields.Children.Add(AmountPick());
        }

        var note = Txt((_r.Event == AlertRuleCheck.SignInEvent
                ? "When the provider refuses the saved sign-in, so live limits stop; not when the access token merely expired (the app renews it the next time it runs) or no sign-in was found. Once per sign-in: again only after a good reading. "
                : "") + "An event stands alone: pick a measure instead to join conditions with AND / OR.", TextSize.Description, false, Muted)
            .With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
        return Joined(Txt("When", TextSize.Description).With(t => t.VerticalAlignment = VerticalAlignment.Center), new StackPanel { Spacing = Space.S, Children = { fields, note } });
    }

    /// <summary>"[− 80 +] % of an app's limit": the share of an app's limit the instruction files reach.</summary>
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
        return Row(box, Txt("% of an app's limit", TextSize.Description, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center));
    }

    /// <summary>"$ [− 20 +] per [day]": the estimated cost and its period.</summary>
    private Control AmountPick()
    {
        var box = Stepper(new NumericUpDown
        {
            Minimum = 1,
            Maximum = AlertRuleCheck.MaxAmount,
            Increment = 5,
            FormatString = "0.##",
            Value = _r.Amount ?? AlertRuleCheck.DefaultAmount
        }, "10000");
        box.ValueChanged += (_, e) =>
        {
            if (e.NewValue is { } v)
            {
                _r.Amount = Math.Clamp(v, 1, AlertRuleCheck.MaxAmount);
                Refresh();
            }
        };
        var period = AlertHoursPick.Pick(_periods, _r.Window == SpendAlerts.Month ? 1 : 0, i => Value(() => _r.Window = _periods[i]));
        static TextBlock Word(string s) => Txt(s, TextSize.Description, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center);
        ShowProjects();
        return Row(Word("$"), box, Word("per"), period, Word("in"), _projects.Free());
    }

    private readonly ContentControl _projects = new();

    /// <summary>"All projects" or one the logs of this month name (offered once they are read).</summary>
    private void ShowProjects()
    {
        var names = (_usage ?? []).SelectMany(a => a.Result.Buckets).Select(b => b.Project).Where(p => p.Length > 0)
            .Concat(_r.Project is { } now ? [now] : []).Distinct().Order(StringComparer.CurrentCultureIgnoreCase).ToList();
        _projects.Content = AlertHoursPick.Pick([.. names.Prepend("All projects")], _r.Project == null ? 0 : names.IndexOf(_r.Project) + 1,
            i => Value(() => _r.Project = i == 0 ? null : names[i - 1]));
    }

    /// <summary>The Once per row: hidden for instruction files (once per level, again when they shrink), spend (once per its day or month) and sign-in (once per sign-in).</summary>
    private void ShowOnce()
    {
        foreach (var c in _onceRow)
        {
            c.IsVisible = _r.Event is not (AlertRuleCheck.InstructionsEvent or AlertRuleCheck.SpendEvent or AlertRuleCheck.SignInEvent);
        }
    }

    /// <summary>A line of the editor: its joiner in the form's label column, then its body.</summary>
    private static Grid Joined(Control joiner, Control body)
    {
        var grid = new Grid { ColumnDefinitions = new($"{Widths.LabelXS},*"), ColumnSpacing = Space.L };
        joiner.VerticalAlignment = VerticalAlignment.Top;
        if (joiner is TextBlock)
        {
            joiner.Margin = new Thickness(0, Space.S, 0, 0);   // level with the middle of the first line's pickers
        }

        Grid.SetColumn(body, 1);
        grid.Children.Add(joiner);
        grid.Children.Add(body);
        return grid;
    }
}
