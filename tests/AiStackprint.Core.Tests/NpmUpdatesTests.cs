// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class NpmUpdatesTests : IDisposable
{
    private readonly string _tmp = Directory.CreateTempSubdirectory("ainpm-").FullName;
    private string Roots => Path.Combine(_tmp, "node_modules");

    public void Dispose() => Directory.Delete(_tmp, true);

    private sealed class Registry(Func<Uri, (HttpStatusCode, string)> answer) : HttpMessageHandler
    {
        public List<Uri> Asked { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Asked.Add(request.RequestUri!);
            var (code, body) = answer(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(body) });
        }
    }

    private void Package(string name, string version)
    {
        var dir = Path.Combine(Roots, name.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "package.json"), $$"""{ "name": "{{name}}", "version": "{{version}}" }""");
    }

    private UpdateContext Context(Registry registry, AppDefinition[] defs, Item[]? items = null) => new(defs, items ?? [], new HttpClient(registry), Path.Combine(_tmp, "home"));

    private NpmUpdates Source() => new(() => [Roots]);

    private static AppDefinition App(string id, string npm, string? versions = null, params string[] command) =>
        new() { Id = id, Name = id, Update = new AppUpdate { Npm = npm, Versions = versions, Command = [.. command] } };

    private static (HttpStatusCode, string) Latest(string version) => (HttpStatusCode.OK, $$"""{ "name": "x", "version": "{{version}}" }""");

    [Fact]
    public async Task A_global_npm_package_is_compared_with_the_latest_the_registry_lists_and_only_the_package_name_is_asked()
    {
        Package("@google/gemini-cli", "0.8.2");
        Package("@openai/codex", "0.47.0");
        var registry = new Registry(u => u.AbsolutePath.Contains("gemini", StringComparison.Ordinal) ? Latest("0.9.0") : Latest("0.47.0"));

        var items = await Source().CheckAsync(Context(registry, [App("gemini-cli", "@google/gemini-cli"), App("codex-cli", "@openai/codex")]), TestContext.Current.CancellationToken);

        var gemini = items.Single(i => i.App == "gemini-cli");
        Assert.Equal(("0.8.2", "0.9.0", UpdateStatus.Available, "npm"), (gemini.Installed, gemini.Latest, gemini.Status, gemini.Via));
        Assert.Equal(UpdateStatus.UpToDate, items.Single(i => i.App == "codex-cli").Status);
        Assert.All(registry.Asked, u => Assert.Equal("registry.npmjs.org", u.Host));
        Assert.Contains(registry.Asked, u => u.AbsoluteUri == "https://registry.npmjs.org/@google%2Fgemini-cli/latest");   // a scoped name, its slash encoded
    }

    [Fact]
    public async Task A_native_install_is_read_from_its_versions_folder_by_the_newest_name()
    {
        var versions = Path.Combine(_tmp, "versions");
        Directory.CreateDirectory(versions);
        foreach (var v in new[] { "2.1.326", "2.1.332", "2.1.327", "notes" })
        {
            File.WriteAllText(Path.Combine(versions, v), "x");
        }

        var registry = new Registry(_ => Latest("2.1.340"));
        var items = await Source().CheckAsync(Context(registry, [App("claude-code", "@anthropic-ai/claude-code", versions, "claude", "update")]), TestContext.Current.CancellationToken);

        var item = Assert.Single(items);
        Assert.Equal(("2.1.332", "2.1.340", UpdateStatus.Available, null), (item.Installed, item.Latest, item.Status, item.Via));
    }

    [Fact]
    public async Task An_app_found_on_this_computer_with_no_readable_version_cannot_be_checked_and_one_not_installed_is_left_out()
    {
        var registry = new Registry(_ => Latest("1.0.0"));
        Item[] codexFiles = [new("Config", "config.toml", "Settings", "Codex CLI", "User", "/c") { App = "codex-cli" }];

        var items = await Source().CheckAsync(Context(registry, [App("codex-cli", "@openai/codex"), App("qwen-code", "@qwen-code/qwen-code")], codexFiles), TestContext.Current.CancellationToken);

        var codex = Assert.Single(items);
        Assert.Equal(("codex-cli", UpdateStatus.Unknown), (codex.App, codex.Status));
        Assert.Contains("not recorded", codex.Why!.English, StringComparison.Ordinal);
        Assert.Empty(registry.Asked);   // nothing to compare: nothing asked
    }

    [Fact]
    public async Task An_unknown_package_is_cannot_check_a_server_error_is_a_failure_and_a_bad_name_is_never_asked()
    {
        Package("opencode-ai", "1.0.0");
        var missing = new Registry(_ => (HttpStatusCode.NotFound, "{}"));
        var item = Assert.Single(await Source().CheckAsync(Context(missing, [App("opencode", "opencode-ai")]), TestContext.Current.CancellationToken));
        Assert.Equal(UpdateStatus.Unknown, item.Status);

        var broken = new Registry(_ => (HttpStatusCode.InternalServerError, ""));
        await Assert.ThrowsAsync<SaidException>(() => Source().CheckAsync(Context(broken, [App("opencode", "opencode-ai")]), TestContext.Current.CancellationToken));

        var evil = new Registry(_ => Latest("1.0.0"));
        Assert.Empty(await Source().CheckAsync(Context(evil, [App("x", "../../etc/passwd"), App("y", "pkg name; rm -rf /")]), TestContext.Current.CancellationToken));
        Assert.Empty(evil.Asked);
    }

    [Fact]
    public async Task One_package_shared_by_two_apps_is_asked_once()
    {
        Package("@openai/codex", "0.46.0");
        var registry = new Registry(_ => Latest("0.47.0"));

        await Source().CheckAsync(Context(registry, [App("a", "@openai/codex"), App("b", "@openai/codex")]), TestContext.Current.CancellationToken);

        Assert.Single(registry.Asked);
    }
}
