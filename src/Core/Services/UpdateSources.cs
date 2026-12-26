// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The sources, one per kind of install; a new one is a class in this list (like <c>PluginReaders.All</c>).</summary>
public static class UpdateSources
{
    public static IReadOnlyList<IUpdateSource> All { get; internal set; } = [new NpmUpdates(), new MarketplaceUpdates(), new GitSkillUpdates(), new ToolSkillUpdates()];

    /// <summary>The hosts the sources ask, in order, each once.</summary>
    public static IEnumerable<string> Hosts => All.Select(s => s.Host).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// What <c>updateHosts</c> holds once a host is allowed. When a new kind of source asks a host more than its consent dialog named, this gets a new number,
    /// so the user is asked again and nothing is asked before: api.github.com/2 also covers the repositories of skills installed by a skills tool.
    /// </summary>
    public static string Consent(string host) => host.Equals(GitSkillUpdates.ApiHost, StringComparison.OrdinalIgnoreCase) ? host + "/2" : host;

    public static bool Allowed(Models.Settings s, string host) => s.UpdateHosts.Contains(Consent(host), StringComparer.OrdinalIgnoreCase);

    /// <summary>The host was allowed before it was asked more: its switch says that it asks again.</summary>
    public static bool AsksAgain(Models.Settings s, string host) => !Allowed(s, host) && s.UpdateHosts.Contains(host, StringComparer.OrdinalIgnoreCase);

    public static void Allow(Models.Settings s, string host, bool on)
    {
        s.UpdateHosts.RemoveAll(h => h.Equals(host, StringComparison.OrdinalIgnoreCase) || h.Equals(Consent(host), StringComparison.OrdinalIgnoreCase));
        if (on)
        {
            s.UpdateHosts.Add(Consent(host));
        }
    }
}
