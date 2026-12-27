// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Review… on the rows of unused servers and unused plugins: choose, see what will be done, then remove one after the other.</summary>
internal partial class HealthView
{
    /// <summary>Runs an app's command (the tests put their own here).</summary>
    internal Func<List<string>, string?, Task<(int Code, Phrase Output)>> RunCommand { get; set; } = PluginManager.Run;

    private List<HealthIssue> FindUnused(Dictionary<string, ItemUses> logs)
    {
        var parts = new Dictionary<Item, UseHistory>(ReferenceEqualityComparer.Instance);
        foreach (var (i, use) in x.S.Items.Where(i => i.Plugin != null && i.Kind is "Skill" or "Command" or "Agent").GroupBy(i => i.Kind).SelectMany(k => UseMatch.Items([.. k], logs)))
        {
            parts[i] = use;
        }

        var servers = UseMatch.Servers(x.S.Mcp, logs);
        var plugins = UseMatch.Plugins(x.S.Items.Where(i => i.Kind == "Plugin"), parts, servers);
        return
        [
            .. UseFindings.Servers(servers, UseCells.Today, s => PluginOf(s) is { } p ? ItemBrowser.Installed(p) : null),
            .. UseFindings.Plugins(plugins, UseCells.Today, ItemBrowser.Installed, x.S.Def)
        ];
    }

    private Item? PluginOf(McpServer s) => x.S.Items.Find(i => i.Kind == "Plugin" && i.Name == s.Plugin && s.Apps.Contains(i.App));

    private Button ReviewButton(HealthIssue i)
    {
        Button? b = null;
        b = Btn(T.Get("health.skills.review"), () => Fire.Forget(ReviewAsync(i, b!)));
        return Right(b);
    }

    private async Task ReviewAsync(HealthIssue i, Button b)
    {
        var label = b.Content;
        b.IsEnabled = false;
        try
        {
            await (i.Fix == UseFindings.ReviewServers ? ReviewServersAsync(i, b) : ReviewPluginsAsync(i, b));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or JsonException)
        {
            await Dialogs.Message(x.Owner, T.Get("health.unused.failed"), T.Error(e));
        }
        finally
        {
            b.Content = label;
            b.IsEnabled = true;
        }
    }

    private async Task ReviewServersAsync(HealthIssue i, Button b)
    {
        var d = x.S.Def(i.App);
        var ways = i.Servers.Select(s => ServerRemoval.WayOf(s, d)).ToList();
        var paths = i.Servers.Where((_, n) => ways[n] == ServerRemoval.Way.Lines).Select(s => s.File).Distinct().ToList();
        var files = await Task.Run(() => paths.ToDictionary(p => p, ServerRemoval.Read));
        List<McpServer> By(IReadOnlyList<int> at, ServerRemoval.Way way) => [.. at.Where(n => ways[n] == way).Select(n => i.Servers[n])];
        List<(ServerRemoval.Change? Change, List<McpServer> Servers)> Changes(IReadOnlyList<int> at) =>
            [.. By(at, ServerRemoval.Way.Lines).GroupBy(s => s.File).Select(g => (ServerRemoval.Plan(g.Key, files[g.Key].Text, files[g.Key].Stamp, [.. g]), g.ToList()))];

        Control? What(IReadOnlyList<int> at)
        {
            var all = new StackPanel { Spacing = Space.L };
            if (By(at, ServerRemoval.Way.Command) is { Count: > 0 } run)
            {
                all.Children.Add(Dialogs.Commands(run.Select(s => ServerRemoval.Command(s, d!))));
            }

            foreach (var (change, _) in Changes(at))
            {
                if (change == null)
                {
                    return null;
                }

                all.Children.Add(Dialogs.FileChange(change.Path, change.Removed, change.Lines));
            }

            return all;
        }

        IReadOnlyList<int>? chosen = null;
        await Dialogs.ReviewUnusedChoice(T.Get("health.unused.servers.title"), T.Get("health.unused.servers.text", ("count", i.Servers.Count), ("days", ItemUseReader.Days), ("app", x.AppName(i.App))),
            [.. i.Servers.Select((s, n) => ServerRow(s, ways[n]))], What, T.Get("health.unused.servers.backup"), n => T.Get("health.unused.servers.ok", ("count", n)), r => chosen = r).ShowDialog<bool>(x.Owner);
        if (chosen is not { Count: > 0 } ticked)
        {
            return;
        }

        await RemoveAsync(b, "health.unused.servers.done",
        [
            .. Changes(ticked).Select(c => (string.Join(", ", c.Servers.Select(s => s.Name)), c.Servers.Count, (Func<Task<(int, Phrase)>>)(() => Task.Run(() =>
            {
                ServerRemoval.Apply(c.Change!, c.Servers, x.AppName(i.App));
                return (0, Phrase.Raw(""));
            })))),
            .. By(ticked, ServerRemoval.Way.Command).Select(s => (s.Name, 1, (Func<Task<(int, Phrase)>>)(() => Task.Run(() => ServerRemoval.Run(s, d!, RunCommand)))))
        ]);
    }

    private Dialogs.Unused ServerRow(McpServer s, ServerRemoval.Way way)
    {
        if (s.Plugin != null)
        {
            var from = T.Get("health.hooks.fromPlugin", ("plugin", s.Plugin));
            return PluginOf(s) is { } plugin ? new(s.Name, from, T.Get("health.hooks.openPlugin"), () => x.Open(plugin)) : new(s.Name, from, T.Get("common.openFile"), () => PathUtil.OpenFile(s.File));
        }

        var detail = string.Join(" · ", new[] { s.Project is { } p ? Ctx.ProjectName(p) : null, Path.GetFileName(s.File), s.What }.OfType<string>());
        return way == ServerRemoval.Way.None ? new(s.Name, detail, T.Get("common.openFile"), () => PathUtil.OpenFile(s.File)) : new(s.Name, detail);
    }

    private async Task ReviewPluginsAsync(HealthIssue i, Button b)
    {
        var d = x.S.Def(i.App)!;
        List<string> Command(Item p) => PluginManager.Build(d.PluginCommands!.Remove, p.Name, p.Scope ?? "user");
        IReadOnlyList<int>? chosen = null;
        await Dialogs.ReviewUnusedChoice(T.Get("health.unused.plugins.title"), T.Get("health.unused.plugins.text", ("count", i.Items.Count), ("days", ItemUseReader.Days)),
            [.. i.Items.Select(p => new Dialogs.Unused(p.Name, Holds(p)))], at => Dialogs.Commands(at.Select(n => Command(i.Items[n]))),
            T.Get("health.unused.plugins.again"), n => T.Get("health.unused.plugins.ok", ("count", n)), r => chosen = r).ShowDialog<bool>(x.Owner);
        if (chosen is not { Count: > 0 } ticked)
        {
            return;
        }

        await RemoveAsync(b, "health.unused.plugins.done", [.. ticked.Select(n => i.Items[n]).Select(p => (p.Name, 1, (Func<Task<(int, Phrase)>>)(async () =>
        {
            var command = Command(p);
            var (code, output) = await Task.Run(() => RunCommand(command, p.Project));
            if (code == 0)
            {
                AppActions.Note(ChangeKind.PluginRemove, d, p.Name, command);
            }

            return (code, output);
        })))]);
    }

    /// <summary>"2 skills · 1 server": what the plugin adds.</summary>
    private string Holds(Item p)
    {
        int Of(string kind) => x.S.Items.Count(i => i.Kind == kind && i.Plugin == p.Name && i.App == p.App && i.Project == p.Project);
        var servers = x.S.Mcp.Count(s => s.Plugin == p.Name && s.Apps.Contains(p.App));
        return string.Join(" · ", new[] { ("common.skills", Of("Skill")), ("common.commands", Of("Command")), ("common.agents", Of("Agent")), ("common.servers", servers) }
            .Where(c => c.Item2 > 0).Select(c => T.Get(c.Item1, ("count", c.Item2))));
    }

    /// <summary>One after the other; the first that fails ends it, with what the app said. Those removed before it stay removed.</summary>
    private async Task RemoveAsync(Button b, string doneText, IReadOnlyList<(string Name, int Count, Func<Task<(int Code, Phrase Output)>> Run)> steps)
    {
        b.Content = Busy.Spinner();
        var done = 0;
        foreach (var (name, count, run) in steps)
        {
            string? failed = null;
            try
            {
                var (code, output) = await run();
                failed = code == 0 ? null : T.Get(output);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or JsonException or System.ComponentModel.Win32Exception)
            {
                failed = T.Error(e);
            }

            if (failed != null)
            {
                var before = done > 0 ? "\n\n" + T.Get(doneText, ("count", done)) : "";
                await Dialogs.Message(x.Owner, T.Get("health.unused.failedOne", ("name", name)), (failed == "" ? T.Get("dialog.noOutput") : failed) + before, mono: true);
                x.Rescan();
                return;
            }

            done += count;
        }

        Toast.Show(T.Get(doneText, ("count", done)));
        x.Rescan();
    }
}
