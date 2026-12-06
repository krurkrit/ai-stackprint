// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using Avalonia;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>Drawing the chart: the ribbons, then the bars and their labels.</summary>
internal sealed partial class FlowChart
{
    private const double First = 0.7, Second = 0.6;   // the entrance: apps to kinds sweep in over the first 70 %, kinds to levels from 60 % on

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
            var swept = _time >= 1 ? 1 : ribbon.Leaving ? Ease((_time - Second) / (1 - Second)) : Sweep(Math.Min(_time / First, 1), _flow.Ribbons[n].AppIndex, _flow.Apps.Count);
            if (swept <= 0)
            {
                continue;
            }

            var shown = swept >= 1 || ribbon.Leaving ? 1 : FadeShown(ribbon, b.X + b.Width * swept, b.Right);
            var lit = calm || n == _hot || ribbon.Kind == _hotKind;
            using (context.PushClip(new Rect(b.X, 0, b.Width * swept, layout.Height)))
            {
                Paint(context, ribbon, Brush(keys[ribbon.Kind]), calm ? Rest : lit ? Hot : Dim, lit ? 1 : DimEnd, shown);
            }
        }

        for (var i = 0; i < _flow.Apps.Count; i++)
        {
            context.DrawRectangle(Brush(W.BorderKey), null, layout.Apps[i], Radius.XS, Radius.XS);
            Label(context, layout.Apps[i], _flow.Apps[i].Name, Count(_flow.Apps[i].Count), false);
        }

        for (var i = 0; i < _flow.Levels.Count; i++)
        {
            context.DrawRectangle(Brush(W.BorderKey), null, layout.Levels[i], Radius.XS, Radius.XS);
            Label(context, layout.Levels[i], _flow.Levels[i].Name, Count(_flow.Levels[i].Count), true);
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

    private string Count(int n) => Shown(n).ToString("N0", CultureInfo.CurrentCulture);

    /// <summary>A kind's label: "Skills · 161".</summary>
    private string KindLabel(int kind, int count) => _flow.Kinds[kind].Name + " · " + count.ToString("N0", CultureInfo.CurrentCulture);

    /// <summary>A node's name and count on one line beside its bar, every label the same: "Claude Code · 150".</summary>
    private void Label(DrawingContext c, Rect bar, string name, string count, bool right)
    {
        var line = Text(name + " · " + count, W.Text);
        var x = right ? bar.Right + Space.M : bar.Left - Space.M - line.Width;
        c.DrawText(line, new Point(x, bar.Center.Y - line.Height / 2));
    }
}
