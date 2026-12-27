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
    public const string Outages = "outages", Release = "release", Npm = "npm", Skills = "skills", Benchmarks = "benchmarks", Images = "images", Languages = "languages";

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
            return new NetworkUse(d.Id, Phrase.Raw(d.Name), p.AlsoAsks is { } also ? Phrase.Of("network.limitsAnd", ("also", also)) : null, [p.Host], p.Sends, s.Settings.LimitsEnabled.Contains(d.Id), limits?.Asked(d.Id)) { App = d };
        })];

    /// <summary>Apps whose limits could be read but that were not found on this computer, or are hidden (a hidden app is not scanned).</summary>
    public static IReadOnlyList<string> NotHere(AppState s) =>
        [.. s.LimitDefs.Where(d => LimitProviders.Find(d.Limits) != null && !Shown(s, d)).Select(d => $"{d.Name} ({LimitProviders.Find(d.Limits)!.Host})").Order(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Everything else.</summary>
    public static IReadOnlyList<NetworkUse> Others(AppState s)
    {
        var st = s.Settings;
        DateTime? Checked(string host) => UpdateSources.All.Where(u => u.Host == host).Select(u => s.Updates.Sources.GetValueOrDefault(u.Id)?.CheckedUtc).Max();
        NetworkUse Source(string id, Phrase name, string host, Phrase sends) => new(id, name, Phrase.Of("network.onceADay"), [host], sends, st.CheckItemUpdates && UpdateSources.Allowed(st, host), Checked(host))
        {
            AsksAgain = st.CheckItemUpdates && UpdateSources.AsksAgain(st, host)
        };
        return
        [
            new(Release, Phrase.Of("network.release"), Phrase.Of("network.onceADay"), [UpdateCheck.Host, Downloads], Phrase.Of("network.release.sends", ("host", Downloads)), st.CheckUpdates, Later(s.State.UpdateCheckedUtc, s.State.ModelDataCheckedUtc)),
            new(Languages, Phrase.Of("network.languages"), Phrase.Of("network.onceADay"), [UpdateCheck.Host], Phrase.Of("network.languages.sends"), st.CheckLanguages, s.State.LanguagesCheckedUtc),
            Source(Npm, Phrase.Of("network.npm"), NpmUpdates.RegistryHost, Phrase.Of("network.npm.sends")),
            Source(Skills, Phrase.Of("network.skills"), GitSkillUpdates.ApiHost, Phrase.Of("network.skills.sends")),
            new(Benchmarks, Phrase.Of("network.benchmarks"), Phrase.Of("network.onceADay"), [BenchmarkUpdate.Host], Phrase.Of("network.benchmarks.sends"), st.BenchmarksEnabled && !string.IsNullOrWhiteSpace(s.State.BenchmarkKey), s.State.BenchmarkCheckedUtc),
            new(Outages, Phrase.Of("network.outages"), Phrase.Of("network.outages.when"), [.. ProviderStatus.Hosts.Values], Phrase.Of("network.outages.sends"), st.CheckStatus, null),
            new(Images, Phrase.Of("network.images"), Phrase.Of("network.images.when"), [], Phrase.Of("network.images.sends"), st.LoadWebImages, null)
        ];
    }

    /// <summary>Turns off everything that uses the network by itself, Update automatically too. The caller saves.</summary>
    public static void TurnAllOff(Settings st)
    {
        st.LimitsEnabled.Clear();
        st.UpdateHosts.Clear();
        st.CheckUpdates = st.AutoUpdate = st.CheckItemUpdates = st.BenchmarksEnabled = st.CheckStatus = st.LoadWebImages = st.CheckLanguages = false;
    }

    private static bool Shown(AppState s, AppDefinition d) => s.Settings.LimitsEnabled.Contains(d.Id) || s.Apps.Any(a => a.Id == (d.AccountOf ?? d.Id) && a.Installed);

    private static DateTime? Later(DateTime? a, DateTime? b) => a is { } x && b is { } y ? x > y ? x : y : a ?? b;
}
