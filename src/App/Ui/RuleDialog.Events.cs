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
/// The two events as conditions: the measure picker of a rule's only line also offers "resets" (a window's reset) and "instruction files reach"
/// (a share of an app's limit). An event stands alone, so its line has no Add condition, Add group or ×; picking a measure again brings back the
/// conditions it replaced.
/// </summary>
internal sealed partial class RuleDialog
{
    private static readonly string[] _eventLabels = ["resets", "instruction files reach"];
    private static readonly string[] _eventIds = [AlertRuleCheck.ResetsEvent, AlertRuleCheck.InstructionsEvent];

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
        _r.Window = id == AlertRuleCheck.ResetsEvent ? _r.Window ?? _kept?.Items.FirstOrDefault()?.Window ?? "long" : null;
        _r.Percent = id == AlertRuleCheck.InstructionsEvent ? _r.Percent ?? AlertRuleCheck.DefaultPercent : null;
        ShowOnce();
    }

    private void FromEvent(IAlertMeasure m)
    {
        var window = _r.Window;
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
    }

    /// <summary>"When [Long window] [resets]" or "When [instruction files reach] [− 80 +] % of an app's limit", and why it stands alone.</summary>
    private Control EventBody()
    {
        var fields = new WrapPanel { ItemSpacing = Space.S, LineSpacing = Space.S };
        if (_r.Event == AlertRuleCheck.ResetsEvent)
        {
            fields.Children.Add(WindowPick(_r.Window, w => Value(() => _r.Window = w)));
        }

        fields.Children.Add(MeasurePick(null, true));
        if (_r.Event == AlertRuleCheck.InstructionsEvent)
        {
            fields.Children.Add(PercentPick());
        }

        var note = Txt("An event stands alone: pick a measure instead to join conditions with AND / OR.", TextSize.Caption, false, Muted)
            .With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
        return Joined(Txt("When", TextSize.Small).With(t => t.VerticalAlignment = VerticalAlignment.Center), new StackPanel { Spacing = Space.S, Children = { fields, note } });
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
        return Row(box, Txt("% of an app's limit", TextSize.Small, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center));
    }

    /// <summary>The Once per row: hidden for instruction files, which alert once per level and re-arm when the files shrink.</summary>
    private void ShowOnce()
    {
        foreach (var c in _onceRow)
        {
            c.IsVisible = _r.Event != AlertRuleCheck.InstructionsEvent;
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
