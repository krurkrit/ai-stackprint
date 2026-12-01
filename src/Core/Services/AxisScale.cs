// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

namespace AiStackprint.Services;

/// <summary>
/// A chart's value axis: the top is the largest value rounded up so that it splits into <see cref="Sections"/> even steps with no more digits
/// than the largest value has (2.7M in 4 → steps of 0.7M up to 2.8M, not 0.675M). Labels share one unit (K, M, B) chosen from the largest value.
/// </summary>
public sealed record AxisScale(double Top, double Step, int Sections, double Unit, string Suffix, int Decimals)
{
    /// <param name="max">The largest value to show (above 0).</param>
    /// <param name="whole">Values are counts (tokens): a step is never under 1.</param>
    public static AxisScale For(double max, int sections = 4, bool whole = false)
    {
        if (max <= 0 || double.IsNaN(max) || double.IsInfinity(max))
        {
            max = 1;
        }

        // The precision of the largest value's first two digits (2.7M → 0.1M): a step is a whole number of it
        var precision = Math.Pow(10, Math.Floor(Math.Log10(max)) - 1);
        if (whole)
        {
            precision = Math.Max(precision, 1);
        }

        var step = Math.Ceiling((max / sections / precision) - 1e-9) * precision;
        var (unit, suffix) = max switch
        {
            >= 1e9 => (1e9, "B"),
            >= 1e6 => (1e6, "M"),
            >= 1e3 => (1e3, "K"),
            _ => (1.0, "")
        };
        var decimals = Math.Max(0, (int)Math.Ceiling(-Math.Log10(precision / unit) - 1e-9));
        return new(step * sections, step, sections, unit, suffix, decimals);
    }

    /// <summary>The value at grid line <paramref name="i"/> (0 at the bottom, <see cref="Sections"/> at the top).</summary>
    public double At(int i) => Step * i;

    /// <summary>The label of grid line <paramref name="i"/>: "0", "0.7M", "1.4M"; <paramref name="prefix"/> goes before the number ("$").</summary>
    public string Label(int i, string prefix = "")
    {
        if (i == 0)
        {
            return prefix + "0";
        }

        var format = Decimals == 0 ? "0" : "0." + new string('#', Decimals);
        return prefix + (At(i) / Unit).ToString(format, CultureInfo.InvariantCulture) + Suffix;
    }
}
