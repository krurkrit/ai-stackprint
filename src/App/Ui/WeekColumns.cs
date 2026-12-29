// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>
/// The columns of <see cref="WeekCard"/> with a thin line between them: all in one row when each keeps <see cref="Widths.WeekColumn"/>, else three to a row, then two.
/// A last row that is not full shares the width among what it has. The first column (the chart) is wider.
/// </summary>
internal sealed class WeekColumns : Panel
{
    private const double FirstShare = 1.35;
    private const double Gap = Space.Page;   // the line is in the middle of it

    private readonly Border[] _lines;   // one for each column but the first: at its left, or above it when it begins a row

    public WeekColumns(params Control[] columns)
    {
        Children.AddRange(columns);
        _lines = [.. columns.Skip(1).Select(_ => new Border { IsHitTestVisible = false }.Themed(Border.BackgroundProperty, W.BorderKey))];
        LogicalChildren.AddRange(_lines);
        VisualChildren.AddRange(_lines);   // not in Children: they are no columns
    }

    /// <summary>How many columns stand in a row of this width.</summary>
    internal static int PerRow(double width, int count)
    {
        bool Fit(int n) => (n * Widths.WeekColumn) + ((n - 1) * Gap) <= width;
        return Fit(count) ? count : Fit(3) ? Math.Min(3, count) : Math.Min(2, count);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? (Children.Count * (Widths.WeekColumn + Gap)) - Gap : availableSize.Width;
        var height = 0.0;
        foreach (var row in Rows(width))
        {
            foreach (var (child, _, w) in row)
            {
                child.Measure(new Size(w, double.PositiveInfinity));
            }

            height += row.Max(c => c.Child.DesiredSize.Height) + (height > 0 ? Gap : 0);
        }

        foreach (var line in _lines)
        {
            line.Measure(availableSize);
        }

        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var y = 0.0;
        var at = 0;
        foreach (var row in Rows(finalSize.Width))
        {
            var height = row.Max(c => c.Child.DesiredSize.Height);
            foreach (var (child, x, w) in row)
            {
                child.Arrange(new Rect(x, y, w, height));
                if (at++ > 0)
                {
                    _lines[at - 2].Arrange(x > 0 ? new Rect(x - (Gap / 2), y, Stroke.Thin, height) : new Rect(0, y - (Gap / 2), finalSize.Width, Stroke.Thin));
                }
            }

            y += height + Gap;
        }

        return finalSize;
    }

    private List<List<(Control Child, double X, double Width)>> Rows(double width)
    {
        var rows = new List<List<(Control, double, double)>>();
        foreach (var row in Children.Chunk(PerRow(width, Children.Count)))
        {
            double Share(Control c) => ReferenceEquals(c, Children[0]) ? FirstShare : 1;
            var one = Math.Max(0, width - ((row.Length - 1) * Gap)) / row.Sum(Share);
            var x = 0.0;
            var placed = new List<(Control, double, double)>();
            foreach (var c in row)
            {
                placed.Add((c, x, one * Share(c)));
                x += (one * Share(c)) + Gap;
            }

            rows.Add(placed);
        }

        return rows;
    }
}
