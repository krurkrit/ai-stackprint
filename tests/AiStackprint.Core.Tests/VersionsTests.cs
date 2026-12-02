// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class VersionsTests
{
    [Theory]
    [InlineData("1.2.0", "1.3.0", VersionOrder.Newer)]
    [InlineData("v1.2.0", "1.2.0", VersionOrder.Same)]
    [InlineData("1.2", "1.2.0", VersionOrder.Same)]                       // missing parts are zero
    [InlineData("1.9.0", "1.10.0", VersionOrder.Newer)]                   // numbers, not text
    [InlineData("2026.4.0", "2026.11.2", VersionOrder.Newer)]
    [InlineData("2.0.21", "2.0.14", VersionOrder.Older)]
    [InlineData("1.2.3-beta.1", "1.2.3", VersionOrder.Newer)]             // a release is newer than its pre-release
    [InlineData("1.2.3", "1.2.3-rc.1", VersionOrder.Older)]
    [InlineData("1.2.3-beta.2", "1.2.3-beta.10", VersionOrder.Newer)]     // pre-release numbers are numbers
    [InlineData("1.2.3-alpha", "1.2.3-beta", VersionOrder.Newer)]
    [InlineData("1.2.3+build5", "1.2.3+build9", VersionOrder.Same)]       // build metadata is ignored
    [InlineData("0.46.0", "0.46.0", VersionOrder.Same)]
    [InlineData("a1b2c3d", "e4f5a6b", VersionOrder.Different)]            // hashes cannot be put in order
    [InlineData("a1b2c3d", "A1B2C3D", VersionOrder.Same)]
    [InlineData("a1b2c3d", "a1b2c3d4e5f60718293a4b5c6d7e8f9012345678", VersionOrder.Same)]    // a short hash is the start of its full hash
    [InlineData("a1b2c3", "a1b2c3d4e5f60718293a4b5c6d7e8f9012345678", VersionOrder.Different)]  // too short to be sure
    [InlineData("a1b2c3d", "a1b2c3e4e5f60718293a4b5c6d7e8f9012345678", VersionOrder.Different)]
    [InlineData("1.2.3", "latest", VersionOrder.Different)]
    [InlineData("", "", VersionOrder.Same)]
    [InlineData(null, "1.0.0", VersionOrder.Different)]
    public void Versions_are_put_in_order_the_way_packages_write_them(string? installed, string? latest, VersionOrder order) => Assert.Equal(order, Versions.Compare(installed, latest));

    [Fact]
    public void Only_a_newer_latest_is_an_update_and_an_unorderable_difference_counts_as_one()
    {
        Assert.True(Versions.IsNewer("1.0.0", "1.0.1"));
        Assert.False(Versions.IsNewer("1.0.1", "1.0.0"));
        Assert.Equal(UpdateStatus.Available, UpdateStatus.Of("1.0.0", "1.0.1"));
        Assert.Equal(UpdateStatus.Available, UpdateStatus.Of("a1b2c3d", "e4f5a6b"));
        Assert.Equal(UpdateStatus.UpToDate, UpdateStatus.Of("1.0.0", "1.0.0"));
        Assert.Equal(UpdateStatus.UpToDate, UpdateStatus.Of("2.0.0", "1.9.0"));   // ahead of the latest: nothing to update
    }
}
