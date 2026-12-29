// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The list behind Settings › Network: complete (the source code names no other host), right about what is on, and all of it can be turned off.</summary>
public sealed partial class NetworkUsesTests
{
    /// <summary>Hosts the code names without asking them: a claim's name inside a sign-in token, and the document type of a macOS login entry.</summary>
    private static readonly string[] _notAsked = ["api.openai.com", "www.apple.com"];

    /// <summary>The files that make requests. A new one must get its row in <see cref="NetworkUses"/> before it is added here.</summary>
    private static readonly string[] _clients = ["BenchmarkUpdate.cs", "LanguageUpdate.cs", "Limits.cs", "ModelDataUpdate.cs", "ProviderStatus.cs", "ServerAddress.cs", "UpdateCheck.cs", "UpdateChecker.cs", "WebImages.cs"];

    [GeneratedRegex(@"https?://([a-z0-9-]+(?:\.[a-z0-9-]+)+)", RegexOptions.IgnoreCase)]
    private static partial Regex Address();

    [GeneratedRegex(@"\b\w*Host\w*\s*=>?\s*""([^""]+)""")]
    private static partial Regex NamedHost();

    [GeneratedRegex(@"new HttpClient\(|HttpClient \w+ \{ get; set; \} = new\(")]
    private static partial Regex Client();

    private static IEnumerable<(string File, string Line)> Code([CallerFilePath] string here = "")
    {
        var d = new DirectoryInfo(Path.GetDirectoryName(here)!);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "AiStackprint.slnx")))
        {
            d = d.Parent;
        }

        return Directory.EnumerateFiles(Path.Combine(d!.FullName, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar))
            .SelectMany(f => File.ReadLines(f).Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal)).Select(l => (Path.GetFileName(f), l)));
    }

    [Fact]
    public void Every_host_named_in_the_code_is_on_the_list()
    {
        var named = Code().SelectMany(c => Address().Matches(c.Line).Concat(NamedHost().Matches(c.Line)).Select(m => (c.File, Host: m.Groups[1].Value))).ToList();

        Assert.Contains(named, n => n.Host == "chatgpt.com");   // the search finds what it should
        Assert.Contains(named, n => n.Host == "registry.npmjs.org");
        Assert.Empty(named.Where(n => !NetworkUses.Hosts.Contains(n.Host) && !_notAsked.Contains(n.Host)).Select(n => $"{n.File}: {n.Host}").Distinct());
    }

    [Fact]
    public void Requests_are_made_only_in_the_known_files() =>
        Assert.Equal(_clients, Code().Where(c => Client().IsMatch(c.Line)).Select(c => c.File).Distinct().Order(StringComparer.Ordinal));

    private static AppState State()
    {
        var s = new AppState
        {
            Defs = [new() { Id = "claude-code", Name = "Claude Code", Limits = "claude" }, new() { Id = "codex-cli", Name = "Codex CLI", Limits = "codex" }, new() { Id = "cursor", Name = "Cursor", Limits = "cursor" }],
            Apps = [new("claude-code", "Claude Code", "agent", null, true, null), new("codex-cli", "Codex CLI", "agent", null, true, null), new("cursor", "Cursor", "editor", null, false, null)]
        };
        s.Settings.LimitsEnabled = ["codex-cli"];
        return s;
    }

    [Fact]
    public void Limits_list_the_installed_apps_and_name_the_others()
    {
        var s = State();

        var rows = NetworkUses.Limits(s, null);

        Assert.Equal([("Claude Code", false), ("Codex CLI", true)], rows.Select(r => (r.Name.English, r.On)));
        Assert.Equal("chatgpt.com", Assert.Single(rows[1].Hosts));
        Assert.Equal("Its saved sign-in and account id", rows[1].Sends.English);
        Assert.Equal(["Cursor (cursor.com)"], NetworkUses.NotHere(s));
    }

    [Fact]
    public void A_hidden_app_is_not_called_missing()
    {
        var s = State();
        s.Settings.HiddenApps = ["claude-code"];
        s.Apps = [.. s.Apps.Where(a => a.Id != "claude-code")];   // the scan leaves it out

        Assert.Contains("Claude Code (api.anthropic.com)", NetworkUses.NotHere(s));   // the page says "Not found here, or hidden"
    }

    [Fact]
    public void Everything_starts_off_and_turns_off_again()
    {
        var s = State();
        s.Settings.LimitsEnabled = [];
        Assert.DoesNotContain(NetworkUses.Others(s), u => u.On);

        var st = s.Settings;
        st.LimitsEnabled = ["claude-code", "codex-cli"];
        st.CheckUpdates = st.AutoUpdate = st.CheckItemUpdates = st.BenchmarksEnabled = st.CheckStatus = st.LoadWebImages = st.CheckLanguages = true;
        s.State.BenchmarkKey = "k";
        foreach (var h in UpdateSources.Hosts)
        {
            UpdateSources.Allow(st, h, true);
        }

        Assert.All(NetworkUses.Others(s).Concat(NetworkUses.Limits(s, null)), u => Assert.True(u.On, u.Name.English));

        NetworkUses.TurnAllOff(st);

        Assert.DoesNotContain(NetworkUses.Others(s).Concat(NetworkUses.Limits(s, null)), u => u.On);
        Assert.False(st.AutoUpdate);
        Assert.False(st.CheckLanguages);
        Assert.Empty(st.UpdateHosts);
    }

    [Fact]
    public void A_source_is_on_only_with_the_daily_check_and_an_up_to_date_consent()
    {
        var s = State();
        s.Settings.UpdateHosts = [NpmUpdates.RegistryHost, GitSkillUpdates.ApiHost];
        NetworkUse Row(string id) => NetworkUses.Others(s).Single(u => u.Id == id);

        Assert.False(Row(NetworkUses.Npm).On);   // allowed, but the daily check is off

        s.Settings.CheckItemUpdates = true;
        var at = new DateTime(2026, 12, 26, 9, 12, 0, DateTimeKind.Utc);
        s.Updates = new(at, new() { ["npm"] = new(at, true, Phrase.Raw("Up to date"), []) });

        Assert.Equal((true, at), (Row(NetworkUses.Npm).On, Row(NetworkUses.Npm).LastCheck));
        Assert.Equal((false, true, null), (Row(NetworkUses.Skills).On, Row(NetworkUses.Skills).AsksAgain, Row(NetworkUses.Skills).LastCheck));
    }
}
