// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public class PaletteGeneratorTests
{
    private const uint Blue = 0xFF1958BB, Orange = 0xFFF7791A;

    private static ChartColors G(string mode) => new()
    {
        Mode = mode,
        PerRound = 8,
        LightnessStep = .06,
        ChromaStep = -.02,
        HueSpan = 120,
        LightnessEnd = .62,
        ChromaEnd = .06
    };

    public static TheoryData<string> Formulas => [.. ChartColors.Modes.Where(m => m != ChartColors.Gray)];

    [Theory]
    [MemberData(nameof(Formulas))]
    public void Color_0_is_the_base_exactly_and_every_color_is_opaque_srgb(string mode)
    {
        foreach (var b in new[] { Blue, Orange, 0x801958BBu })
        {
            var colors = PaletteGenerator.Generate(b, 40, G(mode));
            Assert.Equal(40, colors.Length);
            Assert.Equal(b | 0xFF000000, colors[0]);
            Assert.All(colors, c => Assert.Equal(0xFFu, c >> 24));
        }
    }

    [Theory]
    [MemberData(nameof(Formulas))]
    public void One_or_two_colors_and_none_work(string mode)
    {
        Assert.Empty(PaletteGenerator.Generate(Blue, 0, G(mode)));
        Assert.Equal([Blue], PaletteGenerator.Generate(Blue, 1, G(mode)));
        Assert.Equal(2, PaletteGenerator.Generate(Blue, 2, G(mode)).Length);
    }

    [Theory]
    [InlineData(ChartColors.GoldenAngle)]
    [InlineData(ChartColors.PhaseLoop)]
    [InlineData(ChartColors.HueStep)]
    [InlineData(ChartColors.ArcSpan)]
    [InlineData(ChartColors.Combined)]
    public void Modes_never_repeat_a_color_however_many_rounds(string mode)
    {
        var colors = PaletteGenerator.Generate(Blue, 40, G(mode));   // 5 rounds of 8
        Assert.Equal(colors.Length, colors.Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(Formulas))]
    public void A_color_depends_on_its_place_only_never_on_how_many_are_made(string mode)
    {
        var few = PaletteGenerator.Generate(Blue, 5, G(mode));
        Assert.Equal(few, PaletteGenerator.Generate(Blue, 50, G(mode)).Take(5));
    }

    [Fact]
    public void Later_rounds_fall_halfway_then_a_quarter_of_the_way_between()
    {
        var g = G(ChartColors.ArcSpan);
        g.PerRound = 3;   // 0°, 60°, 120°; then 30°, 90°; then 15°, 75°; then 45°, 105°
        var colors = PaletteGenerator.Generate(Blue, 9, g);
        var h0 = Oklch.From(Blue).H;
        double[] want = [0, 60, 120, 30, 90, 15, 75, 45, 105];
        for (var i = 1; i < colors.Length; i++)
        {
            Assert.InRange(Turn(h0 + want[i], Oklch.From(colors[i]).H), 0, 3);
        }

        Assert.Equal([0, 0, 0, 1, 1, 2, 2, 3, 3], Enumerable.Range(0, 9).Select(i => PaletteGenerator.Round(i, g)));
    }

    [Fact]
    public void Hue_step_goes_round_the_wheel_at_one_lightness()
    {
        var g = G(ChartColors.HueStep);
        g.PerRound = 6;
        var colors = PaletteGenerator.Generate(Blue, 6, g);
        var (l0, _, h0) = Oklch.From(Blue);
        for (var i = 1; i < colors.Length; i++)
        {
            var (l, _, h) = Oklch.From(colors[i]);
            Assert.Equal(l0, l, 2);
            Assert.InRange(Turn(h0 + 60 * i, h), 0, 3);
        }
    }

    [Fact]
    public void A_phase_loop_round_falls_between_the_hues_of_the_one_before()
    {
        var g = G(ChartColors.PhaseLoop);
        g.PerRound = 4;
        g.LightnessStep = 0;
        g.ChromaStep = 0;
        var colors = PaletteGenerator.Generate(Blue, 8, g);   // 2 rounds of 4: 0°, 90°, 180°, 270°, then 45°, 135°…
        var h0 = Oklch.From(Blue).H;
        Assert.InRange(Turn(h0 + 45, Oklch.From(colors[4]).H), 0, 3);
        Assert.InRange(Turn(h0 + 135, Oklch.From(colors[5]).H), 0, 3);
    }

    [Fact]
    public void A_phase_loops_later_rounds_turn_back_before_white_or_gray()
    {
        var g = G(ChartColors.PhaseLoop);
        g.LightnessStep = .1;
        g.ChromaStep = -.05;
        var colors = PaletteGenerator.Generate(0xFFF7791A, 8 * 30, g);   // 30 rounds: unbounded, lightness would pass 1 by round 3
        Assert.All(colors.Skip(8), c => Assert.InRange(Oklch.From(c).L, .29, .91));
        Assert.True(colors.Skip(8).Max(c => Oklch.From(c).C) > .1);   // chroma comes back up after reaching the floor
        Assert.True(colors.Skip(8 * 10).Distinct().Count() > 8 * 15);
    }

    [Fact]
    public void Golden_angle_lightens_every_second_color()
    {
        var colors = PaletteGenerator.Generate(Blue, 3, G(ChartColors.GoldenAngle));
        var l0 = Oklch.From(Blue).L;
        Assert.Equal(l0 + .06, Oklch.From(colors[1]).L, 2);
        Assert.Equal(l0, Oklch.From(colors[2]).L, 2);
    }

    [Fact]
    public void A_ramp_keeps_the_hue_and_ends_at_the_end_lightness()
    {
        var g = G(ChartColors.Ramp);
        g.PerRound = 5;
        var colors = PaletteGenerator.Generate(Blue, 5, g);
        var h0 = Oklch.From(Blue).H;
        Assert.Equal(.62, Oklch.From(colors[^1]).L, 2);
        Assert.All(colors.Skip(1), c => Assert.InRange(Turn(h0, Oklch.From(c).H), 0, 3));
    }

    [Fact]
    public void Arc_span_and_combined_end_the_hue_span_away()
    {
        var h0 = Oklch.From(Blue).H;
        var arc = G(ChartColors.ArcSpan);
        var combined = G(ChartColors.Combined);
        arc.PerRound = combined.PerRound = 4;
        Assert.InRange(Turn(h0 + 120, Oklch.From(PaletteGenerator.Generate(Blue, 4, arc)[^1]).H), 0, 3);
        Assert.InRange(Turn(h0 + 120, Oklch.From(PaletteGenerator.Generate(Blue, 4, combined)[^1]).H), 0, 4);
    }

    [Fact]
    public void Slots_are_the_palette_then_the_run_from_the_palettes_length_on_and_gray_adds_none()
    {
        uint[] palette = [Blue, Orange, 0xFF056A3E];
        var golden = G(ChartColors.GoldenAngle);
        Assert.Equal(palette, PaletteGenerator.Slots(palette, G(ChartColors.Gray), 30));
        Assert.Equal(palette, PaletteGenerator.Slots(palette, G("unknown"), 30));
        var slots = PaletteGenerator.Slots(palette, golden, 30);
        Assert.Equal(30, slots.Length);
        Assert.Equal(palette, slots.Take(3));
        Assert.Equal(PaletteGenerator.Generate(Blue, 30, golden).Skip(3), slots.Skip(3));   // slot k is color k−1 of the run
        Assert.Equal(2, PaletteGenerator.Slots(palette, golden, 2).Length);
    }

    [Fact]
    public void A_generated_color_added_to_the_palette_is_not_shown_again()
    {
        uint[] palette = [Blue, Orange];
        var golden = G(ChartColors.GoldenAngle);
        var before = PaletteGenerator.Slots(palette, golden, 10);
        var added = PaletteGenerator.Slots([.. palette, before[2]], golden, 10);   // the next color, added with +
        Assert.Equal(before, added);
        var picked = PaletteGenerator.Slots([.. palette, before[5]], golden, 10);   // a later one, added from the generated colors
        Assert.Equal(picked.Length, picked.Distinct().Count());
        Assert.Equal(before[5], picked[2]);
    }

    [Fact]
    public void A_formula_that_makes_the_palettes_own_color_over_and_over_still_fills_the_slots()
    {
        var flat = G(ChartColors.Ramp);
        var (l, c, _) = Oklch.From(Blue);
        flat.LightnessEnd = l;
        flat.ChromaEnd = c;   // every color the same as the first
        Assert.Equal(6, PaletteGenerator.Slots([Blue], flat, 6).Length);
    }

    /// <summary>How far apart two hues are, in degrees (0 to 180).</summary>
    private static double Turn(double a, double b)
    {
        var d = Math.Abs(((a - b) % 360 + 360) % 360);
        return Math.Min(d, 360 - d);
    }
}
