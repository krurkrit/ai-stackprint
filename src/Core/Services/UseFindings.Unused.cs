// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

public static partial class UseFindings
{
    /// <summary>The area of the row of unused servers.</summary>
    public const string ServersArea = "MCP servers";

    /// <summary>
    /// A row per app for the MCP servers no session called in 90 days: yours and those of plugins. Left out: one in a file others share or the organization's, one turned off,
    /// and a plugin's when the plugin is new. A config file does not say when a server was added, so one of yours can be new.
    /// </summary>
    /// <param name="pluginInstalled">The day the plugin of a server came on this computer; null when it is not known.</param>
    public static List<HealthIssue> Servers(IReadOnlyDictionary<McpServer, UseHistory> servers, DateOnly today, Func<McpServer, DateOnly?> pluginInstalled) =>
        [.. servers.Where(s => !s.Key.Off && s.Key.Apps.Count > 0 && (s.Key.Plugin != null ? s.Key.Level == "User" : ServerRemoval.Yours(s.Key))
                && s.Value.Unused(today, s.Key.Plugin != null ? pluginInstalled(s.Key) : DateOnly.MinValue))
            .Select(s => s.Key).GroupBy(s => s.Apps[0]).Select(g =>
                new HealthIssue(ServersArea, "", g.Key, new(Phrase.Of("finding.server.unused", ("count", g.Count()), ("days", ItemUseReader.Days)), false)) { Servers = [.. g.OrderBy(s => s.Plugin != null)], Fix = ReviewServers })];

    /// <summary>
    /// A row per app for the plugins with nothing used in 90 days, where the app can remove one. Left out: one with hooks or a language server (they work without leaving a use
    /// in the logs), one a project shares, and a new one.
    /// </summary>
    public static List<HealthIssue> Plugins(IReadOnlyDictionary<Item, UseHistory> plugins, DateOnly today, Func<Item, DateOnly?> installed, Func<string, AppDefinition?> app) =>
        [.. plugins.Where(p => p.Key.Provides?.Any(k => k is "hooks" or "lsp") != true && p.Key.Scope is null or "user" or "local" && app(p.Key.App)?.PluginCommands is { Remove.Count: > 0 }
                && p.Value.Unused(today, installed(p.Key)))
            .Select(p => p.Key).GroupBy(p => p.App).Select(g =>
                new HealthIssue("Plugins", "", g.Key, new(Phrase.Of("finding.plugin.unused", ("count", g.Count()), ("days", ItemUseReader.Days)), false)) { Items = [.. g], Fix = ReviewPlugins })];
}
