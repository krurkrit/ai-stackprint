// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class PermissionsTests : IDisposable
{
    private readonly string _tmp = Directory.CreateTempSubdirectory("aiperms-").FullName;
    public void Dispose() => Directory.Delete(_tmp, true);

    private string Write(string rel, string text)
    {
        var f = Path.Combine(_tmp, rel.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(f)!);
        File.WriteAllText(f, text);
        return f;
    }

    private static Item Settings(string path, string app, string level = "User", string? project = null) =>
        new("Config", Path.GetFileName(path), "Settings", "App", level, path)
        {
            App = app,
            Project = project
        };

    private static Permission One(List<Permission> all, string rule) => Assert.Single(all, p => p.Rule.Contains(rule, StringComparison.Ordinal));

    [Fact]
    public void Claude_Code_rules_modes_and_sandbox_are_read_with_their_risk()
    {
        var f = Write("work/.claude/settings.local.json", """
            { "permissions": { "allow": ["Bash(*)", "Bash(npm run test:*)", "WebFetch(domain:github.com)"], "ask": ["Bash(git push:*)"], "deny": ["Read(~/.ssh/**)"],
                               "defaultMode": "bypassPermissions" },
              "sandbox": { "enabled": true, "autoAllowBashIfSandboxed": true } }
            """);
        var all = Permissions.Read([Settings(f, "claude-code", "Local", "/work")], []);

        Assert.Equal(8, all.Count);
        Assert.All(all, p => Assert.Equal(("claude-code", "Local", "/work"), (Assert.Single(p.Apps), p.Level, p.Project)));
        Assert.Equal(("Mode", Permissions.Warning), (One(all, "bypassPermissions").Kind, One(all, "bypassPermissions").Risk));
        Assert.Equal(Permissions.Warning, One(all, "Bash(*)").Risk);
        Assert.Equal(("Allow", Permissions.None), (One(all, "npm run test").Kind, One(all, "npm run test").Risk));
        Assert.Equal("Ask", One(all, "git push").Kind);
        Assert.Equal("Deny", One(all, ".ssh").Kind);
        Assert.Equal(("Sandbox", Permissions.Information), (One(all, "autoAllowBashIfSandboxed").Kind, One(all, "autoAllowBashIfSandboxed").Risk));
    }

    [Fact]
    public void Codex_approval_and_sandbox_are_read_from_the_top_and_from_profiles()
    {
        var f = Write("home/.codex/config.toml", """
            model = "gpt-5.5"
            approval_policy = "on-request"
            sandbox_mode = "workspace-write"   # the default

            [sandbox_workspace_write]
            network_access = true

            [profiles.yolo]
            approval_policy = "never"
            sandbox_mode = "danger-full-access"

            [mcp_servers.fs]
            approval_policy = "never"
            """);
        var all = Permissions.Read([Settings(f, "codex")], []);

        Assert.Equal(5, all.Count);
        Assert.Equal(Permissions.None, One(all, "approval_policy = \"on-request\"").Risk);
        Assert.Equal(("Sandbox", Permissions.Information), (One(all, "network_access").Kind, One(all, "network_access").Risk));
        Assert.Equal(Permissions.Warning, One(all, "[profiles.yolo] approval_policy").Risk);
        Assert.Equal(("Sandbox", Permissions.Warning), (One(all, "danger-full-access").Kind, One(all, "danger-full-access").Risk));
    }

    [Fact]
    public void Gemini_OpenCode_and_Zed_settings_are_read_best_effort()
    {
        var gemini = Write("home/.gemini/settings.json", """{ "tools": { "allowed": ["run_shell_command"], "exclude": ["run_shell_command(rm)"], "autoAccept": true }, "general": { "defaultApprovalMode": "yolo" } }""");
        var opencode = Write("home/.config/opencode/opencode.json", """{ "permission": { "edit": "allow", "bash": { "git push": "ask", "*": "allow" }, "webfetch": "deny" } }""");
        var zed = Write("home/.config/zed/settings.json", """{ "agent": { "always_allow_tool_actions": true } }""");
        var all = Permissions.Read([Settings(gemini, "gemini-cli"), Settings(opencode, "opencode"), Settings(zed, "zed")], []);

        Assert.Equal(Permissions.Warning, Assert.Single(all, p => p.Rule == "run_shell_command").Risk);
        Assert.Equal("Deny", One(all, "run_shell_command(rm)").Kind);
        Assert.Equal(Permissions.Information, One(all, "autoAccept").Risk);
        Assert.Equal(Permissions.Warning, One(all, "yolo").Risk);
        Assert.Equal(Permissions.Information, One(all, "edit: allow").Risk);
        Assert.Equal("Ask", One(all, "git push").Kind);
        Assert.Equal(Permissions.Warning, One(all, "bash \"*\": allow").Risk);
        Assert.Equal("Deny", One(all, "webfetch").Kind);
        Assert.Equal(Permissions.Warning, One(all, "always_allow_tool_actions").Risk);
    }

    [Fact]
    public void Only_hooks_that_run_before_a_tool_are_listed_as_guards()
    {
        Hook[] hooks =
        [
            new("PreToolUse", "Bash", "pwsh -File guard.ps1", "command", "/u/.claude/settings.json") { Apps = ["claude-code"] },
            new("BeforeTool", null, "node check.js", "command", "/u/.gemini/settings.json") { Apps = ["gemini-cli"], Warn = true, Note = Phrase.Raw("script not found") },
            new("Stop", null, "echo done", "command", "/u/.claude/settings.json") { Apps = ["claude-code"] },
        ];
        var all = Permissions.Read([], hooks);

        Assert.Equal(2, all.Count);
        Assert.All(all, p => Assert.Equal("Hook", p.Kind));
        Assert.Equal(("PreToolUse · Bash → pwsh -File guard.ps1", Permissions.None), (all[0].Rule, all[0].Risk));
        Assert.Equal((Permissions.Warning, "script not found"), (all[1].Risk, all[1].Note!.English));
    }

    [Fact]
    public void Broken_or_unrelated_files_give_nothing_and_secrets_are_hidden()
    {
        var broken = Write("a/settings.json", "{ not json");
        var yaml = Write("b/config.yaml", "permissions: {}");
        var secret = Write("c/settings.json", """{ "permissions": { "allow": ["Bash(curl -H 'Authorization: Bearer sk-ant-api03-ABCDEFGHIJKLMNOPQRSTUV' x)"] } }""");
        var all = Permissions.Read([Settings(broken, "a"), Settings(yaml, "b"), Settings(secret, "c")], []);

        var rule = Assert.Single(all).Rule;
        Assert.DoesNotContain("ABCDEFGHIJKLMNOPQRSTUV", rule, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Bash", true)]
    [InlineData("Bash(*)", true)]
    [InlineData("Shell(*)", true)]
    [InlineData("*", true)]
    [InlineData("Bash(npm test)", false)]
    [InlineData("Read(**)", false)]
    public void Any_shell_is_only_an_unrestricted_shell_rule(string rule, bool any) => Assert.Equal(any, Permissions.AnyShell(rule));
}
