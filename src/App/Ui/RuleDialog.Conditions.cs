// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The conditions as a filter builder: each line starts with its joiner ("When", then AND or OR: one per group, so changing it changes the group),
/// then window, measure, at least / under, values, unit and "for M min", its mark from the preview, options and ×. A group is a tinted box with its
/// own lines and Add condition / Add group (not on the deepest level). A change of shape rebuilds the tree; a change of value only refreshes.
/// </summary>
internal sealed partial class RuleDialog
{
    private static readonly string[] _joiners = ["AND", "OR"];
    private static readonly string[] _directions = ["at least", "under"];

    private readonly ContentControl _body = new();
    private readonly List<(AlertNode Node, ContentControl Host)> _marks = [];

    /// <summary>The conditions editor, or nothing for an event; then <see cref="Refresh"/>.</summary>
    private void ShowBody()
    {
        _marks.Clear();
        if (_r.If is { } root)
        {
            var tree = Group(root, 1);
            _body.Content = new StackPanel { Spacing = Space.M, Children = { tree, _reads.Free() } };
        }
        else
        {
            _body.Content = null;
        }

        _body.IsVisible = _body.Content != null;
        _bodyLabel?.IsVisible = _body.IsVisible;   // its empty label is a line tall

        Refresh();
    }

    private Control Group(AlertNode g, int depth)
    {
        var lines = new StackPanel { Spacing = Space.S };
        for (var i = 0; i < g.Items.Count; i++)
        {
            var item = g.Items[i];
            Control joiner = i == 0
                ? Txt("When", TextSize.Small).With(t => t.VerticalAlignment = VerticalAlignment.Center)
                : AlertHoursPick.Pick(_joiners, g.All != null ? 0 : 1, k => Join(g, k == 0));
            var body = item.IsGroup ? GroupBox(item, g, depth + 1) : Line(item, g, depth);
            var grid = new Grid { ColumnDefinitions = new($"{Widths.LabelXS},*"), ColumnSpacing = Space.M };
            joiner.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(body, 1);
            grid.Children.Add(joiner);
            grid.Children.Add(body);
            lines.Children.Add(grid);
        }

        var full = AlertRuleCheck.Count(_r.If!) >= AlertRuleCheck.MaxConditions;
        var adds = Row(Ghost("Add condition", () => Change(() => g.Items.Add(NewCondition()))).With(b => b.IsEnabled = !full));
        if (depth < AlertRuleCheck.MaxDepth)
        {
            ((Panel)adds).Children.Add(Ghost("Add group", () => Change(() => g.Items.Add(Opposite(g, [NewCondition()])))).With(b => b.IsEnabled = !full));
        }

        adds.Margin = new Thickness(Widths.LabelXS + Space.M, 0, 0, 0);
        lines.Children.Add(adds);
        return lines;
    }

    /// <summary>A group inside a group: tinted, with its own joiner's words, its mark and ×.</summary>
    private Border GroupBox(AlertNode g, AlertNode parent, int depth)
    {
        var head = new DockPanel();
        var tail = Row(Mark(g), IconBtn("dismiss", "Remove the group", () => Change(() => parent.Items.Remove(g)), danger: true));
        DockPanel.SetDock(tail, Dock.Right);
        head.Children.Add(tail);
        head.Children.Add(Txt(g.All != null ? "Group · all of these" : "Group · any of these", TextSize.Caption, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center));
        return new Border
        {
            CornerRadius = new CornerRadius(Radius.M),
            Padding = new Thickness(Space.L),
            Child = new StackPanel { Spacing = Space.S, Children = { head, Group(g, depth) } }
        }.Themed(Border.BackgroundProperty, Subtle);
    }

    private Control Line(AlertNode n, AlertNode g, int depth)
    {
        var m = AlertMeasures.Find(n.Measure);
        var fields = new WrapPanel { ItemSpacing = Space.S, LineSpacing = Space.S };
        fields.Children.Add(WindowPick(n.Window, w => Value(() => n.Window = w)));
        var measures = AlertMeasures.All;
        fields.Children.Add(AlertHoursPick.Pick([.. measures.Select(x => x.Label)], Array.IndexOf(measures, m), i => Change(() => Measure(n, measures[i]))));
        fields.Children.Add(AlertHoursPick.Pick(_directions, n.Below != null && n.Above == null ? 1 : 0, i => Value(() =>
        {
            var values = n.Above is { Count: > 0 } a ? a : n.Below ?? [];
            n.Above = i == 0 ? values : null;
            n.Below = i == 1 ? values : null;
        })));
        var box = new TextBox { Text = string.Join(", ", (n.Above ?? n.Below ?? []).Select(v => v.ToString("0.##", CultureInfo.InvariantCulture))), Width = Widths.LabelXS };
        box.TextChanged += (_, _) => Value(() => SetValues(n, box.Text));
        fields.Children.Add(box);
        fields.Children.Add(Unit(n, m));
        if (m?.CanLast == true)
        {
            var mins = new TextBox { Text = n.For is > 0 ? n.For.Value.ToString(CultureInfo.InvariantCulture) : "", PlaceholderText = "0", Width = Widths.ColLevel };
            mins.TextChanged += (_, _) => Value(() => n.For = int.TryParse(mins.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var f) && f != 0 ? f : null);
            fields.Children.Add(Row(Txt("for", TextSize.Small, false, Muted), mins, Txt("min", TextSize.Small, false, Muted)));
        }

        var tail = Row(Mark(n), Options(n, g, depth), IconBtn("dismiss", "Remove the condition", () => Change(() => g.Items.Remove(n)), danger: true));
        tail.VerticalAlignment = VerticalAlignment.Top;
        var line = new DockPanel();
        DockPanel.SetDock(tail, Dock.Right);
        line.Children.Add(tail);
        line.Children.Add(fields);
        return line;
    }

    /// <summary>The unit: points or % over the pace, % or hours of time passed, else the measure's own.</summary>
    private Control Unit(AlertNode n, IAlertMeasure? m)
    {
        string[]? choices = n.Measure switch
        {
            "overPace" => ["points", "%"],
            "elapsed" => ["%", "h"],
            _ => null
        };
        if (choices == null)
        {
            return Txt((m?.Unit(n) ?? "").Trim(), TextSize.Small, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center);
        }

        var current = n.Measure == "overPace" ? (n.Unit == "%" ? 1 : 0) : (n.Unit == "h" ? 1 : 0);
        return AlertHoursPick.Pick(choices, current, i => Value(() => n.Unit = i == 0 && n.Measure == "overPace" ? "points" : choices[i]));
    }

    /// <summary>The line's menu: leave it out for an app without the window, and move it into a group of its own.</summary>
    private Button Options(AlertNode n, AlertNode g, int depth)
    {
        var skip = new MenuItem { Header = "Leave out when the app has no such window", ToggleType = MenuItemToggleType.CheckBox, IsChecked = n.Missing == "skip" };
        skip.Click += (_, _) => Value(() => n.Missing = n.Missing == "skip" ? null : "skip");
        var menu = new MenuFlyout { Items = { skip } };
        if (depth < AlertRuleCheck.MaxDepth)
        {
            var into = new MenuItem { Header = "Move into a group" };
            into.Click += (_, _) => Change(() => g.Items[g.Items.IndexOf(n)] = Opposite(g, [n]));
            menu.Items.Add(into);
        }

        var b = IconBtn("settings", "Options", () => { });
        b.Flyout = menu;
        return b;
    }

    /// <summary>The preview's ✓ (a filled dot) or ✗ (a ring) beside a line or group, with its value now as a tip.</summary>
    private ContentControl Mark(AlertNode n)
    {
        var host = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
        _marks.Add((n, host));
        return host;
    }

    private static void Measure(AlertNode n, IAlertMeasure m)
    {
        n.Measure = m.Id;
        n.Unit = m.Id switch
        {
            "overPace" => n.Unit is "points" or "%" ? n.Unit : "points",
            "elapsed" => n.Unit is "%" or "h" ? n.Unit : "%",
            _ => null
        };
        n.For = m.CanLast ? n.For : null;
    }

    private static void SetValues(AlertNode n, string? text)
    {
        var parts = (text ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var values = parts.Select(p => double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : (double?)null).ToList();
        List<double> list = values.All(v => v != null) ? [.. values.Select(v => v!.Value)] : [];
        if (n.Below is { Count: > 0 } || (n.Above == null && n.Below != null))
        {
            n.Below = list;
        }
        else
        {
            n.Above = list;
        }
    }

    /// <summary>AND for every line of the group, or OR.</summary>
    private void Join(AlertNode g, bool and) => Change(() =>
    {
        var items = g.Items;
        g.All = and ? items : null;
        g.Any = and ? null : items;
    });

    /// <summary>A new group joined the other way from <paramref name="parent"/>: an AND group inside an AND group would add nothing.</summary>
    private static AlertNode Opposite(AlertNode parent, List<AlertNode> items) => parent.All != null ? new AlertNode { Any = items } : new AlertNode { All = items };

    /// <summary>A change of the tree's shape: rebuilt.</summary>
    private void Change(Action a)
    {
        a();
        ShowBody();
    }

    /// <summary>A change of a value: the sentence and preview only, so the box being typed in keeps its focus.</summary>
    private void Value(Action a)
    {
        a();
        Refresh();
    }

    private static Button Ghost(string text, Action a)
    {
        var b = Btn(text, a, false, "add");
        b.Background = Avalonia.Media.Brushes.Transparent;
        b.BorderThickness = new Thickness(0);
        b.Padding = new Thickness(Space.S, 0);
        return b.Themed(Avalonia.Controls.Primitives.TemplatedControl.ForegroundProperty, Link);
    }
}
