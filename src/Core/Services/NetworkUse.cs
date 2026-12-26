// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>One thing that uses the network, as Settings › Network lists it (<see cref="NetworkUses"/>).</summary>
/// <param name="When">How often it asks, shown under the name; null when the name says enough.</param>
/// <param name="Hosts">The hosts it asks; empty when they are the addresses written in a file.</param>
/// <param name="Sends">What a request holds.</param>
/// <param name="LastCheck">When it last checked (UTC), where the app keeps that; null otherwise. Limits: the last request of this run.</param>
public sealed record NetworkUse(string Id, string Name, string? When, IReadOnlyList<string> Hosts, string Sends, bool On, DateTime? LastCheck)
{
    /// <summary>The app whose limits it reads; null for anything else.</summary>
    public AppDefinition? App { get; init; }

    /// <summary>It was allowed before its host was asked more: it is off until it is allowed again.</summary>
    public bool AsksAgain { get; init; }
}
