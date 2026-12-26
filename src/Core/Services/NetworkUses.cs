// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Everything in the app that uses the network by itself, with its hosts, what it sends and whether it is on: the one list behind Settings › Network.
/// A new network feature gets a row here and is turned off in <see cref="TurnAllOff"/>; a test fails when the code names a host that is not in <see cref="Hosts"/>.
/// </summary>
public static class NetworkUses
{
    public const string Outages = "outages", Release = "release", Npm = "npm", Skills = "skills", Benchmarks = "benchmarks", Images = "images";

    /// <summary>Where a new version of AI Stackprint is downloaded from.</summary>
    public const string Downloads = "github.com";

    /// <summary>Every host the app itself can ask (web images of a previewed file aside: those are the file's own addresses).</summary>
    public static IReadOnlySet<string> Hosts { get; } =
        LimitProviders.All.Select(p => p.Host).Concat(ProviderStatus.Hosts.Values).Concat(UpdateSources.Hosts).Append(UpdateCheck.Host).Append(BenchmarkUpdate.Host).Append(Downloads).ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Live limits: one row for each app or account that is installed or turned on.</summary>
    public static IReadOnlyList<NetworkUse> Limits(AppState s, LimitsService? limits) =>
        [.. s.LimitDefs.Where(d => LimitProviders.Find(d.Limits) != null && Shown(s, d)).OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase).Select(d =>
        {
            var p = LimitProviders.Find(d.Limits)!;
            return new NetworkUse(d.Id, d.Name, p.AlsoAsks is { } also ? "limits, and " + also : null, [p.Host], p.Sends, s.Settings.LimitsEnabled.Contains(d.Id), limits?.Asked(d.Id)) { App = d };
        })];

    /// <summary>Apps whose limits could be read but that were not found on this computer, or are hidden (a hidden app is not scanned).</summary>
    public static IReadOnlyList<string> NotHere(AppState s) =>
        [.. s.LimitDefs.Where(d => LimitProviders.Find(d.Limits) != null && !Shown(s, d)).Select(d => $"{d.Name} ({LimitProviders.Find(d.Limits)!.Host})").Order(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Everything else.</summary>
    public static IReadOnlyList<NetworkUse> Others(AppState s)
    {
        var st = s.Settings;
        DateTime? Checked(string host) => UpdateSources.All.Where(u => u.Host == host).Select(u => s.Updates.Sources.GetValueOrDefault(u.Id)?.CheckedUtc).Max();
        NetworkUse Source(string id, string name, string host, string sends) => new(id, name, "once a day", [host], sends, st.CheckItemUpdates && UpdateSources.Allowed(st, host), Checked(host))
        {
            AsksAgain = st.CheckItemUpdates && UpdateSources.AsksAgain(st, host)
        };
        return
        [
            new(Release, "AI Stackprint and model data", "once a day", [UpdateCheck.Host, Downloads], $"Nothing about you. {Downloads} is only for the download of a new version, by itself if Update automatically is on", st.CheckUpdates, Later(s.State.UpdateCheckedUtc, s.State.ModelDataCheckedUtc)),
            Source(Npm, "Newer versions of apps", NpmUpdates.RegistryHost, "Package names"),
            Source(Skills, "Newer versions of skills", GitSkillUpdates.ApiHost, "Repository and branch names"),
            new(Benchmarks, "Benchmark scores", "once a day", [BenchmarkUpdate.Host], "Your own API key", st.BenchmarksEnabled && !string.IsNullOrWhiteSpace(s.State.BenchmarkKey), s.State.BenchmarkCheckedUtc),
            new(Outages, "Provider outages", "while a limits card shows", [.. ProviderStatus.Hosts.Values], "Nothing: public status pages", st.CheckStatus, null),
            new(Images, "Web images in previews", "when you preview a file", [], "Only the request, no cookies", st.LoadWebImages, null)
        ];
    }

    /// <summary>Turns off everything that uses the network by itself, Update automatically too. The caller saves.</summary>
    public static void TurnAllOff(Settings st)
    {
        st.LimitsEnabled.Clear();
        st.UpdateHosts.Clear();
        st.CheckUpdates = st.AutoUpdate = st.CheckItemUpdates = st.BenchmarksEnabled = st.CheckStatus = st.LoadWebImages = false;
    }

    private static bool Shown(AppState s, AppDefinition d) => s.Settings.LimitsEnabled.Contains(d.Id) || s.Apps.Any(a => a.Id == (d.AccountOf ?? d.Id) && a.Installed);

    private static DateTime? Later(DateTime? a, DateTime? b) => a is { } x && b is { } y ? x > y ? x : y : a ?? b;
}
