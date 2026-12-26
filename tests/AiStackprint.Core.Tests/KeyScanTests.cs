// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;
using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Keys and sign-in: where each app's credentials are set, never the value (<see cref="KeyScan"/>).</summary>
public sealed class KeyScanTests : IDisposable
{
    private const string Sentinel = "sk-TESTVALUE-123";
    private readonly string _home = Path.Combine(Path.GetTempPath(), "sp-keys-" + Guid.NewGuid().ToString("N"));
    private readonly Dictionary<(string, EnvironmentVariableTarget), string> _env = [];

    public KeyScanTests() => Directory.CreateDirectory(_home);

    public void Dispose() => Directory.Delete(_home, true);

    private KeyScan Scan(bool windows = true) => new(_home, (n, t) => _env.ContainsKey((n, t)), windows);

    private void Write(string rel, string text)
    {
        var path = Path.Combine(_home, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static AppDefinition Claude() => AppCatalog.BuiltIn().Single(a => a.Id == "claude-code");

    [Fact]
    public void A_signed_in_app_with_no_key_reads_signed_in()
    {
        Write(".claude/.credentials.json", "{}");
        PathUtil.OsOverride = "windows";
        var rows = Scan().Rows(Claude());
        var row = Assert.Single(rows);
        Assert.Equal(KeyScan.SignedIn, row.Now);
        Assert.Equal("Sign-in file", Assert.Single(row.Found).Where.English);
        Assert.False(row.Warn);
    }

    [Fact]
    public void A_key_beside_a_subscription_says_which_one_claude_code_uses()
    {
        Write(".claude/.credentials.json", "{}");
        _env[("ANTHROPIC_API_KEY", EnvironmentVariableTarget.User)] = Sentinel;
        PathUtil.OsOverride = "windows";
        var key = Scan().Rows(Claude()).Single(r => r.Label == "API key");
        Assert.Equal(KeyScan.Set, key.Now);
        Assert.Contains("instead of the subscription", key.Note!.English);
        Assert.True(key.Warn);
        Assert.Equal("Windows user variable", Assert.Single(key.Found).Where.English);
    }

    [Fact]
    public void The_same_key_in_a_variable_and_a_shell_profile_is_set_twice_with_the_line()
    {
        _env[("ANTHROPIC_API_KEY", EnvironmentVariableTarget.Process)] = Sentinel;
        Write(".zshrc", "# export ANTHROPIC_API_KEY=old\nalias ll='ls -l'\nexport ANTHROPIC_API_KEY=" + Sentinel + "\n");
        PathUtil.OsOverride = "linux";
        var key = Scan(windows: false).Rows(Claude()).Single(r => r.Label == "API key");
        Assert.Equal(KeyScan.SetTwice, key.Now);
        var profile = key.Found.Single(f => f.Where.English == "Shell profile");
        Assert.Equal(3, profile.Line);   // the commented line 1 does not count
        Assert.Contains(key.Found, f => f.Where.English == "Environment variable");
    }

    [Fact]
    public void A_key_written_in_settings_is_plain_text_and_a_reference_or_helper_is_not()
    {
        Write(".claude/settings.json", "{ \"env\": { \"ANTHROPIC_API_KEY\": \"" + Sentinel + "\", \"ANTHROPIC_AUTH_TOKEN\": \"${GATEWAY}\" }, \"apiKeyHelper\": \"~/bin/key.sh\" }");
        PathUtil.OsOverride = "windows";
        var rows = Scan().Rows(Claude());
        Assert.Equal(KeyScan.PlainText, rows.Single(r => r.Label == "API key").Now);
        Assert.Equal(KeyScan.Set, rows.Single(r => r.Label == "Gateway token").Now);
        Assert.Equal(KeyScan.Set, rows.Single(r => r.Label == "Key helper script").Now);
    }

    [Fact]
    public void Env_yaml_and_store_sources_and_an_app_with_nothing_found()
    {
        var aider = AppCatalog.BuiltIn().Single(a => a.Id == "aider");
        Write(".aider.conf.yml", "model: sonnet\n  openai-api-key: nested-not-top\nanthropic-api-key: " + Sentinel + "\n");
        var row = Assert.Single(Scan().Rows(aider));
        Assert.Equal(KeyScan.PlainText, row.Now);
        Assert.Equal(("anthropic-api-key", 3), (Assert.Single(row.Found).Name, row.Found[0].Line));

        var goose = Assert.Single(Scan().Rows(AppCatalog.BuiltIn().Single(a => a.Id == "goose")));
        Assert.Equal(KeyScan.NotRead, goose.Now);

        var codex = Assert.Single(Scan().Rows(AppCatalog.BuiltIn().Single(a => a.Id == "codex-cli")));
        Assert.Equal(KeyScan.NotSet, codex.Now);
        Assert.Contains("credential store", codex.Note!.English);
    }

    [Fact]
    public void A_gemini_key_in_its_env_file_is_found_on_its_line()
    {
        Write(".gemini/.env", "# keys\nGEMINI_API_KEY=" + Sentinel + "\n");
        var row = Scan().Rows(AppCatalog.BuiltIn().Single(a => a.Id == "gemini-cli")).Single(r => r.Label == "Gemini API key");
        Assert.Equal((".env file", 2, true), (row.Found[0].Where.English, row.Found[0].Line, row.Found[0].PlainText));
    }

    /// <summary>The plan's rule: key detection never returns a value. A sentinel set in every kind of place appears nowhere in what the scan gives back.</summary>
    [Fact]
    public void No_value_is_ever_returned()
    {
        foreach (var target in new[] { EnvironmentVariableTarget.Process, EnvironmentVariableTarget.User, EnvironmentVariableTarget.Machine })
        {
            foreach (var name in new[] { "ANTHROPIC_API_KEY", "GEMINI_API_KEY", "OPENAI_API_KEY", "CLAUDE_CODE_OAUTH_TOKEN" })
            {
                _env[(name, target)] = Sentinel;
            }
        }

        Write(".claude/.credentials.json", "{\"claudeAiOauth\":{\"accessToken\":\"" + Sentinel + "\"}}");
        Write(".claude/settings.json", "{\"env\":{\"ANTHROPIC_API_KEY\":\"" + Sentinel + "\"},\"apiKeyHelper\":\"" + Sentinel + "\"}");
        Write(".bashrc", "export ANTHROPIC_API_KEY=" + Sentinel);
        Write("Documents/PowerShell/Microsoft.PowerShell_profile.ps1", "$env:GEMINI_API_KEY = '" + Sentinel + "'");
        Write(".gemini/.env", "GEMINI_API_KEY=" + Sentinel);
        Write(".env", "OPENAI_API_KEY=" + Sentinel);
        Write(".aider.conf.yml", "openai-api-key: " + Sentinel);
        Write(".codex/auth.json", "{\"OPENAI_API_KEY\":\"" + Sentinel + "\"}");

        foreach (var os in new[] { "windows", "linux" })
        {
            PathUtil.OsOverride = os;
            var rows = Scan(os == "windows").Rows(AppCatalog.BuiltIn());
            Assert.NotEmpty(rows.SelectMany(r => r.Found));
            Assert.DoesNotContain(Sentinel, JsonSerializer.Serialize(rows));
        }
    }
}
