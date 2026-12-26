// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Each step has its row of the graph on its right: the main line with a dot per step (red for an error, blue for you, ringed when bookmarked), and the branches of sub-agents.</summary>
internal partial class ReadableLog
{
    /// <summary>The step and its graph cell. The column also covers the space below a card, so the lines do not break between steps.</summary>
    private Panel GraphRow(Control step, int index, LogEntry e)
    {
        var graph = _graph!;
        var row = new Grid
        {
            RowDefinitions = new RowDefinitions(_compact ? "Auto" : $"Auto,{Space.M}"),   // cards carry the space below them, so the lines run on
            ColumnDefinitions = new ColumnDefinitions("*,Auto")   // the graph has a column of its own, so it covers no text or button of the step
        };
        row.Children.Add(step);
        _showStep[e] = on =>
        {
            step.IsVisible = on;   // the graph stays, so the lines run on over the hidden steps
            if (!_compact)
            {
                row.RowDefinitions[1].Height = new GridLength(on ? Space.M : 0);
            }
        };
        var cell = new AgentGraphCell(graph.Rows[index], graph.Lanes, e.IsError ? "error" : e.Role, null, NodeY(e), () => _marks?.Get(e) != null);
        _marks?.Watch(e, cell.InvalidateVisual);
        // The graph passes clicks through; the lines run unbroken from the first step to the last
        cell.IsHitTestVisible = false;
        Grid.SetColumn(cell, 1);
        Grid.SetRowSpan(cell, _compact ? 1 : 2);
        row.Children.Add(cell);
        return row;
    }

    /// <summary>A sub-agent's card, indented with a bar in the color of its branch, and the agent's name where a run of its steps begins.</summary>
    private Border AsAgentStep(Control step, int i)
    {
        var agent = _graph!.Rows[i].Owner.Agent;
        var key = AgentKey(agent);
        if (i == 0 || _graph.Rows[i - 1].Owner.Agent != agent)
        {
            step = new StackPanel { Spacing = Space.XS, Children = { Txt(T.Get(_graph.Agents[agent]).Split(" · ")[0], TextSize.Badge, true, key), step } };
        }

        return new Border
        {
            BorderThickness = new Thickness(Space.XXS, 0, 0, 0),
            Padding = new Thickness(Space.L, 0, 0, 0),
            Margin = new Thickness(Space.XXXL, 0, 0, 0),
            Child = step
        }.Themed(Border.BorderBrushProperty, key);
    }

    /// <summary>The middle of the first line of a step's card (a row of the compact view has one line); a fixed place while the step is hidden.</summary>
    private Func<Visual, double> NodeY(LogEntry e)
    {
        if (_compact)
        {
            return _ => Heights.LogRow / 2;
        }

        var card = _controls[e];
        return cell => card.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.IsEffectivelyVisible && t.Bounds.Height > 0) is { } line
            && line.TranslatePoint(new Point(0, line.Bounds.Height / 2), cell) is { } middle
            ? middle.Y
            : Sizes.GraphNodeY;
    }

    private readonly Dictionary<LogEntry, Action<bool>> _showStep = [];
    private readonly HashSet<int> _hiddenAgents = [];   // agents (0 = main) the legend chips turned off

    /// <summary>The agents above the steps: a chip for Main and each sub-agent in the color of its branch; click one to hide or show its steps.</summary>
    private WrapPanel AgentLegend(SessionGraph graph)
    {
        var legend = new WrapPanel { Margin = new Thickness(0, 0, 0, Space.M) };
        for (var i = 0; i < graph.Agents.Length; i++)
        {
            var agent = i;
            var key = AgentKey(i);
            var chip = new FilterChip(WithDot(Dot(key), T.Get(graph.Agents[i]), TextSize.Badge, true), T.Get("steps.agent.tip"), on =>
            {
                if (on)
                {
                    _hiddenAgents.Remove(agent);
                }
                else
                {
                    _hiddenAgents.Add(agent);
                }

                for (var n = 0; n < Steps.Count; n++)
                {
                    if (_showStep.TryGetValue(Steps[n], out var show))
                    {
                        show(!_hiddenAgents.Contains(graph.Rows[n].Owner.Agent));
                    }
                }
            });
            legend.Children.Add(chip);
        }

        return legend;
    }
}
