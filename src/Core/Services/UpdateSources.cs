// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>What a source found for one app, plugin or skill.</summary>
/// <param name="Kind">App, Plugin or Skill.</param>
/// <param name="Id">Stable within its kind and app (a package name, a plugin id, a skill path): how a row finds its result after a rescan.</param>
/// <param name="Status"><see cref="UpdateStatus"/>.</param>
/// <param name="Why">For <see cref="UpdateStatus.Unknown"/>: why it cannot be checked ("from a local folder", "no source recorded").</param>
/// <param name="Source">Where the latest version comes from, as shown ("npm package @openai/codex").</param>
public sealed record UpdateItem(string Kind, string Id, string Name, string App, string? Installed, string? Latest, string Status, string? Why = null, string? Source = null)
{
    /// <summary>How it was installed, when that decides the update command ("npm": a global npm package). Only picks between commands built from the app's definition.</summary>
    public string? Via { get; init; }

    public bool Available => Status == UpdateStatus.Available;
}

/// <summary>The three outcomes of a check for one item, as shown and filtered.</summary>
public static class UpdateStatus
{
    public const string Available = "Update available", UpToDate = "Up to date", Unknown = "Cannot check";
    public static readonly string[] All = [Available, UpToDate, Unknown];

    /// <summary>The status for an installed and a latest version.</summary>
    public static string Of(string? installed, string? latest) => Versions.Compare(installed, latest) switch
    {
        VersionOrder.Newer or VersionOrder.Different => Available,
        _ => UpToDate
    };
}

/// <summary>What a source reads: the app definitions and the items of the scan, an HTTP client (tests answer from a function), and the home folder.</summary>
public sealed record UpdateContext(IReadOnlyList<AppDefinition> Defs, IReadOnlyList<Item> Items, HttpClient Http, string Home);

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

/// <summary>The sources, one per kind of install; a new one is a class in this list (like <c>PluginReaders.All</c>).</summary>
public static class UpdateSources
{
    public static IReadOnlyList<IUpdateSource> All { get; internal set; } = [new NpmUpdates(), new MarketplaceUpdates()];

    /// <summary>The hosts the sources ask, in order, each once.</summary>
    public static IEnumerable<string> Hosts => All.Select(s => s.Host).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase);
}
