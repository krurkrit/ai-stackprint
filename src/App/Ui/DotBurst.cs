// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// A round chart of dots: one wedge per value, as wide as its share and as long as its size against the largest, the total in the middle.
/// <see cref="Only"/> lights one wedge, as does the pointer over it.
/// </summary>
internal sealed class DotBurst
{
    private const double Side = 210, Inner = 50, Step = 8, DotRadius = 2, Grow = 0.25;
    private const int Spokes = 40, Rows = 7;   // a spoke every 9 degrees, the first straight up

    private readonly List<Canvas> _wedges = [];

    public DotBurst(IReadOnlyList<(int Value, string Key, string Tip)> values, int total, string caption)
    {
        var root = new Grid { Width = Side, Height = Side, HorizontalAlignment = HorizontalAlignment.Center, Background = Brushes.Transparent };
        var max = values.Max(v => v.Value);
        var spokes = Share([.. values.Select(v => (double)Spokes * v.Value / total)]);
        var angle = 2 * Math.PI / Spokes;
        var spoke = 0;
        foreach (var ((value, key, tip), count) in values.Zip(spokes))
        {
            var wedge = new Canvas { Width = Side, Height = Side, UseLayoutRounding = false };
            var rows = Math.Max(1, (int)Math.Round((double)Rows * value / max));
            for (var i = 0; i < count; i++, spoke++)
            {
                var a = spoke * angle;   // from the top, clockwise
                for (var row = 0; row < rows; row++)
                {
                    var r = DotRadius + row * Grow;
                    var from = Inner + row * Step;
                    // No snapping to whole pixels: it moves dots off the line of their spoke and makes the sizes uneven
                    var dot = new Ellipse { Width = r * 2, Height = r * 2, UseLayoutRounding = false }.Themed(Shape.FillProperty, key);
                    ToolTip.SetTip(dot, tip);
                    Canvas.SetLeft(dot, Side / 2 + from * Math.Sin(a) - r);
                    Canvas.SetTop(dot, Side / 2 - from * Math.Cos(a) - r);
                    wedge.Children.Add(dot);
                }
            }

            _wedges.Add(wedge);
            root.Children.Add(wedge);
        }

        var number = Title(total.ToString("N0"), TextSize.Title).With(t => t.HorizontalAlignment = HorizontalAlignment.Center);
        var label = Txt(caption, TextSize.ChartLabel, false, Muted).With(t => t.HorizontalAlignment = HorizontalAlignment.Center);
        root.Children.Add(new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children = { number, label }
        });
        // By angle, so the room between the dots of a wedge counts too and the light does not flicker
        root.PointerMoved += (_, e) => Only(At(e.GetPosition(root), spokes));
        root.PointerExited += (_, _) => Only(null);
        View = root;
    }

    public Control View { get; }

    /// <summary>The spokes of each wedge: its share of them, at least one, together all of them.</summary>
    private static List<int> Share(List<double> exact)
    {
        var spokes = exact.Select(e => Math.Max(1, (int)e)).ToList();
        while (spokes.Sum() < Spokes)
        {
            spokes[Enumerable.Range(0, spokes.Count).MaxBy(i => exact[i] - spokes[i])]++;
        }

        while (spokes.Sum() > Spokes && spokes.Max() > 1)
        {
            spokes[Enumerable.Range(0, spokes.Count).Where(i => spokes[i] > 1).MinBy(i => exact[i] - spokes[i])]--;
        }

        return spokes;
    }

    /// <summary>The wedge under a point; null in the middle and outside the ring of dots.</summary>
    private static int? At(Point p, List<int> spokes)
    {
        var (dx, dy) = (p.X - Side / 2, p.Y - Side / 2);
        var r = Math.Sqrt(dx * dx + dy * dy);
        if (r < Inner - Step / 2 || r > Inner + (Rows - 0.5) * Step)
        {
            return null;
        }

        var turn = (Math.Atan2(dx, -dy) / (2 * Math.PI) + 1) % 1;   // from the top, clockwise
        var spoke = (int)Math.Round(turn * Spokes) % Spokes;   // the nearest one
        var wedge = 0;
        while (wedge < spokes.Count - 1 && spoke >= spokes[wedge])
        {
            spoke -= spokes[wedge++];
        }

        return wedge;
    }

    /// <summary>Dims every wedge but this one; null lights them all.</summary>
    public void Only(int? wedge)
    {
        for (var i = 0; i < _wedges.Count; i++)
        {
            _wedges[i].Opacity = wedge == null || wedge == i ? 1 : Sizes.Dimmed;
        }
    }
}
