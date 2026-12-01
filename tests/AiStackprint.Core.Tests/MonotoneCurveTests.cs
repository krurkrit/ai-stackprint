// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class MonotoneCurveTests
{
    [Fact]
    public void The_curve_goes_through_every_point()
    {
        (double, double)[] pts = [(0, 0), (1, 10), (3, 12), (4, 40)];
        var s = MonotoneCurve.Segments(pts);

        Assert.Equal(3, s.Count);
        Assert.Equal([(1d, 10d), (3d, 12d), (4d, 40d)], s.Select(x => (x.X, x.Y)));
    }

    [Fact]
    public void Between_two_readings_the_curve_stays_between_their_values()
    {
        (double X, double Y)[] pts = [(0, 0), (1, 30), (2, 31), (3, 31), (4, 80), (5, 5), (6, 6)];
        var s = MonotoneCurve.Segments(pts);

        for (var k = 0; k < s.Count; k++)
        {
            var (lo, hi) = (Math.Min(pts[k].Y, pts[k + 1].Y), Math.Max(pts[k].Y, pts[k + 1].Y));
            Assert.InRange(s[k].C1Y, lo - 1e-9, hi + 1e-9);
            Assert.InRange(s[k].C2Y, lo - 1e-9, hi + 1e-9);
        }
    }

    [Fact]
    public void A_flat_stretch_stays_flat_and_too_few_points_give_nothing()
    {
        var s = MonotoneCurve.Segments([(0, 5), (1, 5), (2, 5)]);

        Assert.All(s, x => Assert.Equal((5d, 5d), (x.C1Y, x.C2Y)));
        Assert.Empty(MonotoneCurve.Segments([(0, 1)]));
        Assert.Single(MonotoneCurve.Segments([(0, 1), (0, 2)]));   // two readings at the same time: no division by zero
    }

    [Fact]
    public void Repeated_whole_percents_are_joined_where_the_value_changes_and_long_flats_stay_flat()
    {
        (double, double)[] pts = [(0, 15), (2, 15), (4, 15), (6, 16), (8, 16), (10, 17), (40, 17), (80, 17), (82, 18)];

        var steps = MonotoneCurve.Steps(pts, 24);

        Assert.Equal([(0d, 15d), (6d, 16d), (10d, 17d), (76d, 17d), (82d, 18d)], steps);   // 17 lasts 70: flat to 6 before 18, so the rise eases in
    }
}
