// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>What Settings › Network says about each use of the network (<see cref="NetworkUses"/>); a row of an app's live limits keeps the app's name and its provider's own words.</summary>
internal static class NetworkNames
{
    public static string Name(NetworkUse u) => u.Id switch
    {
        NetworkUses.Release => T.Get("network.release"),
        NetworkUses.Npm => T.Get("network.npm"),
        NetworkUses.Skills => T.Get("network.skills"),
        NetworkUses.Benchmarks => T.Get("network.benchmarks"),
        NetworkUses.Outages => T.Get("network.outages"),
        NetworkUses.Images => T.Get("network.images"),
        _ => u.Name
    };

    /// <summary>When it is asked, under the name.</summary>
    public static string? When(NetworkUse u) => u.Id switch
    {
        NetworkUses.Release => T.Get("network.onceADay"),
        NetworkUses.Npm => T.Get("network.onceADay"),
        NetworkUses.Skills => T.Get("network.onceADay"),
        NetworkUses.Benchmarks => T.Get("network.onceADay"),
        NetworkUses.Outages => T.Get("network.outages.when"),
        NetworkUses.Images => T.Get("network.images.when"),
        _ => u.When
    };

    public static string Sends(NetworkUse u) => u.Id switch
    {
        NetworkUses.Release => T.Get("network.release.sends", ("host", NetworkUses.Downloads)),
        NetworkUses.Npm => T.Get("network.npm.sends"),
        NetworkUses.Skills => T.Get("network.skills.sends"),
        NetworkUses.Benchmarks => T.Get("network.benchmarks.sends"),
        NetworkUses.Outages => T.Get("network.outages.sends"),
        NetworkUses.Images => T.Get("network.images.sends"),
        _ => u.Sends
    };
}
