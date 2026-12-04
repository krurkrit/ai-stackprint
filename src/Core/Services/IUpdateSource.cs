// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// Where latest versions come from: one source per kind of install (npm packages, a plugin marketplace, an extension registry, git remotes).
/// A source only reads: installed versions from files, never by running the app, and the latest from its host or from a local copy.
/// </summary>
public interface IUpdateSource
{
    /// <summary>Stable id, the key of its saved result.</summary>
    string Id { get; }

    /// <summary>The one host it asks (shown in Settings and its consent dialog); null when it needs no network.</summary>
    string? Host { get; }

    /// <summary>What it is used for, as shown beside its host switch ("Apps installed from npm").</summary>
    string UsedFor { get; }

    /// <summary>Checks everything it knows how to check. Throws <see cref="HttpRequestException"/>, <see cref="System.Text.Json.JsonException"/> or <see cref="IOException"/> when it cannot (the checker keeps its last good result).</summary>
    Task<IReadOnlyList<UpdateItem>> CheckAsync(UpdateContext context, CancellationToken ct);
}
