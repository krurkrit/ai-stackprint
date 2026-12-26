// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class MarketplaceUpdatesTests : IDisposable
{
    private readonly string _tmp = Directory.CreateTempSubdirectory("aimarket-").FullName;
    private string Plugins => Path.Combine(_tmp, ".claude", "plugins");

    public void Dispose() => Directory.Delete(_tmp, true);

    private void Write(string rel, string text)
    {
        var f = Path.Combine(Plugins, rel.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(f)!);
        File.WriteAllText(f, text);
    }

    private static readonly AppDefinition _claude = new() { Id = "claude-code", Name = "Claude Code", PluginFormat = "claude", PluginManifest = "~/.claude/plugins/installed_plugins.json" };

    private async Task<List<UpdateItem>> Check()
    {
        var context = new UpdateContext([_claude], [], new HttpClient(), _tmp);
        return [.. await new MarketplaceUpdates().CheckAsync(context, TestContext.Current.CancellationToken)];
    }

    private void Layout()
    {
        Write("installed_plugins.json", """
            { "version": 2, "plugins": {
              "agent-smith@mk": [ { "scope": "user", "version": "2.5.0", "gitCommitSha": "88ee510da636afc8d92fd06d95b6d43f717afe0b" } ],
              "warp@mk": [ { "scope": "user", "version": "2.4.0", "gitCommitSha": "b32182f111111111111111111111111111111111" },
                           { "scope": "project", "projectPath": "/work/shop", "version": "2.3.0", "gitCommitSha": "c0ffee0111111111111111111111111111111111" } ],
              "postman@mk": [ { "scope": "user", "version": "2.5.0", "gitCommitSha": "d1f1cb9d0fba1c7442469fa68e14846ec966daf0" } ],
              "tracker@mk": [ { "scope": "user", "version": "1.0.0", "gitCommitSha": "aaaaaaaa11111111111111111111111111111111" } ],
              "floating@mk": [ { "scope": "user", "version": "0.4.0", "gitCommitSha": "bbbbbbbb11111111111111111111111111111111" } ],
              "gone@mk": [ { "scope": "user", "version": "1.0.0" } ],
              "orphan@nowhere": [ { "scope": "user", "version": "1.0.0" } ] } }
            """);
        Write("known_marketplaces.json", $$"""{ "mk": { "installLocation": {{System.Text.Json.JsonSerializer.Serialize(Path.Combine(Plugins, "marketplaces", "mk"))}}, "lastUpdated": "2026-12-01T23:04:12.986Z" } }""");
        Write("marketplaces/mk/.claude-plugin/marketplace.json", """
            { "name": "mk", "plugins": [
              { "name": "agent-smith", "version": "2.5.1", "source": "./" },
              { "name": "warp", "source": "./plugins/warp" },
              { "name": "postman", "source": { "source": "url", "url": "https://github.com/x/postman.git", "sha": "d1f1cb9d0fba1c7442469fa68e14846ec966daf0" } },
              { "name": "tracker", "source": { "source": "url", "url": "https://github.com/x/tracker.git", "sha": "eeeeeeee22222222222222222222222222222222" } },
              { "name": "floating", "source": { "source": "url", "url": "https://github.com/x/floating.git" } } ] }
            """);
        Write("marketplaces/mk/plugins/warp/.claude-plugin/plugin.json", """{ "name": "warp", "version": "2.4.0" }""");
    }

    [Fact]
    public async Task Each_installed_plugin_is_compared_with_what_its_marketplace_entry_says()
    {
        Layout();

        var items = await Check();

        UpdateItem Of(string id) => items.Single(i => i.Id == id);
        var smith = Of("agent-smith@mk");   // the entry's own version
        Assert.Equal(("2.5.0", "2.5.1", UpdateStatus.Available), (smith.Installed, smith.Latest, smith.Status));
        Assert.Equal(("claude-code", "Plugin"), (smith.App, smith.Kind));
        Assert.Equal("marketplace mk, refreshed 2026-12-01", smith.Source!.English);

        Assert.Equal(UpdateStatus.UpToDate, Of("warp@mk").Status);            // a plugin inside the marketplace: its own manifest says 2.4.0
        Assert.Equal(UpdateStatus.UpToDate, Of("postman@mk").Status);         // a repository, the same pinned commit
        var tracker = Of("tracker@mk");                                      // a repository, a newer pinned commit
        Assert.Equal((UpdateStatus.Available, "aaaaaaa", "eeeeeee"), (tracker.Status, tracker.Installed is "1.0.0" ? "aaaaaaa" : tracker.Installed, tracker.Latest is null ? "" : "eeeeeee"));
        Assert.Equal(UpdateStatus.Unknown, Of("floating@mk").Status);         // follows the repository's head: only the network knows
        Assert.Contains("pins no version", Of("floating@mk").Why!.English, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_plugin_the_marketplace_dropped_or_one_with_no_marketplace_cannot_be_checked_and_scopes_are_kept_apart()
    {
        Layout();

        var items = await Check();

        Assert.Contains("no longer in the marketplace", items.Single(i => i.Id == "gone@mk").Why!.English, StringComparison.Ordinal);
        Assert.Contains("no marketplace of this name", items.Single(i => i.Id == "orphan@nowhere").Why!.English, StringComparison.Ordinal);
        var warp = items.Where(i => i.Id.StartsWith("warp@mk", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, warp.Count);   // the user copy and the project copy
        Assert.Equal(UpdateStatus.Available, warp.Single(i => i.Id == MarketplaceUpdates.KeyOf("warp@mk", "project", "/work/shop")).Status);   // 2.3.0 against 2.4.0
        Assert.Equal("warp@mk", MarketplaceUpdates.KeyOf("warp@mk", "user", null));
    }

    [Fact]
    public async Task No_plugins_file_means_nothing_to_check_and_a_broken_one_is_a_failure_the_checker_keeps_the_last_result_for()
    {
        Assert.Empty(await Check());

        Write("installed_plugins.json", "{ not json");
        await Assert.ThrowsAsync<IOException>(Check);
    }

    [Fact]
    public async Task A_relative_source_cannot_reach_outside_the_marketplace()
    {
        Layout();
        File.WriteAllText(Path.Combine(_tmp, "evil.json"), "x");
        Write("installed_plugins.json", """{ "plugins": { "sneaky@mk": [ { "scope": "user", "version": "1.0.0" } ] } }""");
        Write("marketplaces/mk/.claude-plugin/marketplace.json", """{ "plugins": [ { "name": "sneaky", "source": "../../../../" } ] }""");
        Write("../../outside/.claude-plugin/plugin.json", """{ "version": "9.9.9" }""");

        var sneaky = Assert.Single(await Check());

        Assert.Equal(UpdateStatus.Unknown, sneaky.Status);   // the manifest outside the marketplace was not read
    }

    [Fact]
    public void A_plugins_update_command_is_the_apps_own_with_the_id_checked()
    {
        var d = new AppDefinition { Id = "claude-code", PluginCommands = new() { Update = ["claude", "plugin", "update", "{plugin}"] } };

        Assert.Equal(["claude", "plugin", "update", "agent-smith@mk"], UpdateManager.PluginCommand(d, "agent-smith@mk"));
        Assert.Throws<SaidException>(() => UpdateManager.PluginCommand(d, "x; rm -rf /"));
        Assert.Null(UpdateManager.PluginCommand(new AppDefinition { Id = "other" }, "a@b"));
    }
}
