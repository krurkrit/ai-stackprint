// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class ChartPaletteSettings
{
    /// <summary>The most colors a round can have: more would put neighbors too close to tell apart.</summary>
    private const int MaxPerRound = 24;

    /// <summary>The mode's name in the list, and what it does.</summary>
    private static readonly Dictionary<string, (string NameId, string NoteId)> _modes = new()
    {
        [ChartColors.Gray] = ("chartColors.mode.gray", "chartColors.mode.gray.note"),
        [ChartColors.PhaseLoop] = ("chartColors.mode.phaseLoop", "chartColors.mode.phaseLoop.note"),
        [ChartColors.GoldenAngle] = ("chartColors.mode.goldenAngle", "chartColors.mode.goldenAngle.note"),
        [ChartColors.HueStep] = ("chartColors.mode.hueStep", "chartColors.mode.hueStep.note"),
        [ChartColors.ArcSpan] = ("chartColors.mode.arcSpan", "chartColors.mode.arcSpan.note"),
        [ChartColors.Ramp] = ("chartColors.mode.ramp", "chartColors.mode.ramp.note"),
        [ChartColors.Combined] = ("chartColors.mode.combined", "chartColors.mode.combined.note"),
    };

    /// <summary>"Generate colors" with the mode, then only the values that mode uses.</summary>
    private static Control Generator(Settings st, Action<Action> change)
    {
        var g = st.ChartColors;
        var mode = _modes.ContainsKey(g.Mode) ? g.Mode : ChartColors.Gray;
        var names = _modes.Values.Select(m => T.Get(m.NameId)).Order(StringComparer.CurrentCultureIgnoreCase).ToList();   // in the list by name, A to Z
        var combo = AppearanceSection.Combo(names, T.Get(_modes[mode].NameId), n => change(() => g.Mode = _modes.First(m => T.Get(m.Value.NameId) == n).Key));
        var values = new WrapPanel { ItemSpacing = Space.XL, LineSpacing = Space.M };
        void Value(string label, double min, double max, double step, string format, double value, Action<double> set) =>
            values.Children.Add(Row(Txt(label, TextSize.Description, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center), Number(min, max, step, format, value, v => change(() => set(v)))));

        if (mode is not (ChartColors.Gray or ChartColors.GoldenAngle))
        {
            Value(T.Get("chartColors.colorsPerRound"), 1, MaxPerRound, 1, "0", g.PerRound, v => g.PerRound = (int)v);
        }

        if (mode is ChartColors.PhaseLoop or ChartColors.GoldenAngle)
        {
            Value(mode == ChartColors.PhaseLoop ? T.Get("chartColors.lightnessPerRound") : T.Get("chartColors.lightnessStep"), -1, 1, .01, "0.00", g.LightnessStep, v => g.LightnessStep = v);
        }

        if (mode == ChartColors.PhaseLoop)
        {
            Value(T.Get("chartColors.chromaPerRound"), -.4, .4, .01, "0.00", g.ChromaStep, v => g.ChromaStep = v);
        }

        if (mode is ChartColors.Ramp or ChartColors.Combined)
        {
            Value(T.Get("chartColors.endLightness"), 0, 1, .01, "0.00", g.LightnessEnd, v => g.LightnessEnd = v);
            Value(T.Get("chartColors.endChroma"), 0, .4, .01, "0.00", g.ChromaEnd, v => g.ChromaEnd = v);
        }

        if (mode is ChartColors.ArcSpan or ChartColors.Combined)
        {
            Value(T.Get("chartColors.hueSpan"), -360, 360, 5, "0", g.HueSpan, v => g.HueSpan = v);
        }

        var sp = new StackPanel
        {
            Spacing = Space.M,
            Margin = new Thickness(Widths.Label + Space.XL, 0, 0, 0),   // under the color columns
            Children = { Row(Txt(T.Get("chartColors.generateColors"), TextSize.Body, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center), combo), Txt(T.Get(_modes[mode].NoteId), TextSize.Description, false, Muted) }
        };
        if (values.Children.Count > 0)
        {
            sp.Children.Add(values);
        }

        return sp;
    }

    /// <summary>[−  value  +]; the setting changes once the typed value is read.</summary>
    private static NumericUpDown Number(double min, double max, double step, string format, double value, Action<double> set)
    {
        var box = Stepper(new NumericUpDown
        {
            Minimum = (decimal)min,
            Maximum = (decimal)max,
            Increment = (decimal)step,
            FormatString = format,
            Value = (decimal)Math.Clamp(value, min, max)
        }, "-0.00");
        box.ValueChanged += (_, e) =>
        {
            if (e.NewValue is { } v && Math.Abs((double)v - value) > 1e-9)
            {
                value = (double)v;
                set(value);
            }
        };
        return box;
    }
}
