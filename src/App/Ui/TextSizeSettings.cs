// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Appearance › Fonts › Text sizes: one row for each step of the type scale (<see cref="TextSteps"/>): how it gets its size (linked to Body, Body plus some px, or its own px),
/// the px it has now, ↺, and a sample of it at that size. A step with no rule is linked, so nothing moves until one is changed.
/// </summary>
internal static class TextSizeSettings
{
    private const string LinkText = "Link to Body", AdjustText = "Adjust Body", SetText = "Set";
    private const int AdjustMin = -10, AdjustMax = 40;

    private static readonly Dictionary<string, string> _samples = new()
    {
        [TextSteps.Tiny] = "30 days · 0 · 500 · 1,000",
        [TextSteps.Small] = "Last scanned 08:41 · 3 findings",
        [TextSteps.Subtitle] = "Skills in this project",
        [TextSteps.Title] = "Plan and limits",
        [TextSteps.Page] = "Appearance",
        [TextSteps.Display] = "1.2M",
    };

    public static IEnumerable<(TextStep Step, Control Control, Control Sample)> Rows(Settings st, Action<Action> change)
    {
        var body = new FontRuleSet(st.Fonts).Resolve(FontRoles.Body).Size;
        foreach (var step in TextSteps.All)
        {
            var px = TextSteps.Resolve(step.Key, st.TextSizes, body);
            yield return (step, Control(st, change, step, body, px), Sample(step, px));
        }
    }

    private static Control Control(Settings st, Action<Action> change, TextStep step, double body, double px)
    {
        var has = st.TextSizes.TryGetValue(step.Key, out var rule);
        var mode = !has ? FontMode.Link : rule!.Mode;
        var modes = new List<string> { LinkText, AdjustText, SetText };
        var current = mode switch { FontMode.Adjust => AdjustText, FontMode.Set => SetText, _ => LinkText };
        var combo = AppearanceSection.Combo(modes, current, pick => change(() =>
        {
            if (pick == LinkText)
            {
                st.TextSizes.Remove(step.Key);
            }
            else   // keep the size it has now, so a change of mode moves nothing by itself
            {
                st.TextSizes[step.Key] = pick == AdjustText
                    ? new TextSizeRule { Mode = FontMode.Adjust, Value = Math.Clamp(Math.Round(px - body), AdjustMin, AdjustMax) }
                    : new TextSizeRule { Mode = FontMode.Set, Value = Math.Round(px) };
            }
        }));
        ToolTip.SetTip(combo, "How this step gets its size: its ratio to Body, Body plus some px, or its own px");

        var parts = new List<Control> { combo };
        if (has && mode == FontMode.Adjust)
        {
            parts.Add(Stepper(rule!.Value, AdjustMin, AdjustMax, "+0;-0;0", v => change(() => rule.Value = v)));   // +2, −4
        }
        else if (has)
        {
            parts.Add(Stepper(rule!.Value, (int)TextSteps.Min, (int)TextSteps.Max, "0", v => change(() => rule.Value = v)));
        }

        parts.Add(Txt($"{px:0.#} px", TextSize.Caption, false, Muted).With(t => t.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center));
        var reset = IconBtn("arrow_reset", "Back to Body's ratio", () => change(() => st.TextSizes.Remove(step.Key)));
        reset.IsEnabled = has;
        parts.Add(reset);
        return Row([.. parts]);
    }

    private static NumericUpDown Stepper(double value, int min, int max, string format, Action<double> set)
    {
        var box = W.Stepper(new NumericUpDown
        {
            Minimum = min,
            Maximum = max,
            Increment = 1,
            FormatString = format,
            Value = (decimal)Math.Clamp(Math.Round(value), min, max)
        }, "+00");
        box.ValueChanged += (_, e) =>
        {
            if (e.NewValue is { } v && Math.Abs((double)v - value) > 0.001)
            {
                value = (double)v;
                set(value);
            }
        };
        return box;
    }

    /// <summary>The step's sample at its own size in px (not scaled again): the Heading weight for the titles and numbers, the Body weight for the small text.</summary>
    private static Control Sample(TextStep step, double px)
    {
        var heading = step.Key is not ("tiny" or "small");
        var sample = Txt(_samples[step.Key]).With(t =>
        {
            t.FontSize = px;
            t.LineHeight = Size(TextSize.Line(px / Scale));
            t.FontWeight = heading ? Heading : Body;
            if (heading && HeadingFont != null)
            {
                t.FontFamily = HeadingFont;
            }
        });
        return sample;
    }
}
