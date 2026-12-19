// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The sources, one per kind of install; a new one is a class in this list (like <c>PluginReaders.All</c>).</summary>
public static class UpdateSources
{
    public static IReadOnlyList<IUpdateSource> All { get; internal set; } = [new NpmUpdates(), new MarketplaceUpdates(), new GitSkillUpdates()];

    /// <summary>The hosts the sources ask, in order, each once.</summary>
    public static IEnumerable<string> Hosts => All.Select(s => s.Host).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase);
}
