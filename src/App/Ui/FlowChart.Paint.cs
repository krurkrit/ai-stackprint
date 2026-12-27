// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using Avalonia;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>Drawing the chart: the ribbons, then the bars and their labels.</summary>
internal sealed partial class FlowChart
{
    private const double Into = 1.0 / 3;   // the entrance: apps to kinds over the first third, then kinds to levels at half that speed over the rest

    public override void Render(DrawingContext context)
    {
        if (Bounds.Width <= Widths.Legend * 2 || _flow.Empty)
        {
            return;
        }

        var layout = Build(Bounds.Width);
        var keys = KindKeys(_flow);
        var calm = _hot < 0 && _hotKind < 0;
        for (var n = 0; n < layout.Bands.Count; n++)
        {
            var ribbon = layout.Bands[n];
            var b = ribbon.Drawn.Bounds;
            var swept = _time >= 1 ? 1
                : ribbon.Leaving ? Sweep(Math.Clamp((_time - Into) / (1 - Into), 0, 1), ribbon.Kind, _flow.Kinds.Count)
                : Sweep(Math.Min(_time / Into, 1), _flow.Ribbons[n].AppIndex, _flow.Apps.Count);
            if (swept <= 0)
            {
                continue;
            }

            var shown = swept >= 1 ? 1 : FadeShown(ribbon, b.X + b.Width * swept, b.Right);
            var lit = calm || n == _hot || ribbon.Kind == _hotKind;
            using (context.PushClip(new Rect(b.X, 0, b.Width * swept, layout.Height)))
            {
                Paint(context, ribbon, Brush(keys[ribbon.Kind]), calm ? Rest : lit ? Hot : Dim, lit ? 1 : DimEnd, shown);
            }
        }

        for (var i = 0; i < _flow.Apps.Count; i++)
        {
            context.DrawRectangle(Brush(W.BorderKey), null, layout.Apps[i], Radius.XS, Radius.XS);
            Label(context, layout.Apps[i], AppName(_flow.Apps[i]), Shown(_flow.Apps[i].Count), false);
        }

        for (var i = 0; i < _flow.Levels.Count; i++)
        {
            context.DrawRectangle(Brush(W.BorderKey), null, layout.Levels[i], Radius.XS, Radius.XS);
            Label(context, layout.Levels[i], LevelName(_flow.Levels[i]), Shown(_flow.Levels[i].Count), true);
        }

        for (var i = 0; i < _flow.Kinds.Count; i++)
        {
            context.DrawRectangle(Brush(keys[i]), null, layout.Kinds[i], Radius.XS, Radius.XS);
            var pill = layout.KindLabels[i];   // on the ribbons: a backing in the page's color (the chart has no card) keeps it readable
            context.DrawRectangle(Tint(Brush(W.MainKey), Backing), null, pill, Radius.S, Radius.S);
            var line = Text(KindLabel(i, Shown(_flow.Kinds[i].Count)), W.Text, i == _hotKind);
            context.DrawText(line, new Point(pill.X + Space.S, pill.Center.Y - line.Height / 2));
        }
    }

    private const double Backing = 0.88;

    /// <summary>A kind's label: "Skills · 161".</summary>
    private string KindLabel(int kind, int count) => NodeLabel(ItemNames.Kinds(_flow.Kinds[kind].Id!), count);

    /// <summary>A node's name on screen and its count: "Claude Code · 150".</summary>
    private static string NodeLabel(string name, int count) => name + " · " + count.ToString("N0", CultureInfo.CurrentCulture);

    /// <summary>Where the level labels end, from the chart's left: past its width, a label is outside the card.</summary>
    internal double LabelsEnd => _flow.Levels.Select((l, i) => Build(Bounds.Width).Levels[i].Right + Space.M + Text(NodeLabel(LevelName(l), l.Count), W.Text).Width).Max();

    /// <summary>A node's name and count on one line beside its bar, every label the same: "Claude Code · 150".</summary>
    private void Label(DrawingContext c, Rect bar, string name, int count, bool right)
    {
        var line = Text(NodeLabel(name, count), W.Text);
        var x = right ? bar.Right + Space.M : bar.Left - Space.M - line.Width;
        c.DrawText(line, new Point(x, bar.Center.Y - line.Height / 2));
    }
}
