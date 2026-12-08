// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public class LimitAccountsTests
{
    private static readonly string _root = Path.Combine(Path.GetTempPath(), "accounts");
    private static readonly AppDefinition _claude = new() { Id = "claude", Name = "Claude Code", Limits = "claude" };

    [Fact]
    public void An_account_is_an_app_of_its_own_named_after_its_folder()
    {
        var s = SettingsStore.Defaults();
        var own = Path.Combine(_root, ".claude");

        var work = LimitAccounts.Add(s, _claude, Path.Combine(_root, ".claude-work"), own)!;
        var other = LimitAccounts.Add(s, _claude, Path.Combine(_root, "x", ".claude-work"), own)!;

        Assert.Equal(("work", "work 2"), (work.Name, other.Name));
        var def = LimitAccounts.Definitions([_claude], s).First();
        Assert.Equal(("claude@work", "Claude Code · work", "claude"), (def.Id, def.Name, def.AccountOf));
        Assert.Empty(def.Logs);
        Assert.Null(LimitAccounts.Add(s, _claude, own, own));
        Assert.Null(LimitAccounts.Add(s, _claude, work.Folder + Path.DirectorySeparatorChar, own));
    }

    [Fact]
    public void An_account_is_saved_and_loaded_back()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var file = Path.Combine(dir, "settings.json");
            var s = SettingsStore.Defaults();
            var a = LimitAccounts.Add(s, _claude, Path.Combine(dir, ".claude-work"), dir)!;

            SettingsStore.Save(s, file);

            Assert.Equal(a, Assert.Single(SettingsStore.Load(file).LimitAccounts));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Removing_an_account_also_turns_its_live_limits_off()
    {
        var s = SettingsStore.Defaults();
        var a = LimitAccounts.Add(s, _claude, Path.Combine(_root, "b"), _root)!;
        s.LimitsEnabled.Add(LimitAccounts.Id(a));

        LimitAccounts.Remove(s, LimitAccounts.Id(a));

        Assert.Empty(s.LimitAccounts);
        Assert.Empty(s.LimitsEnabled);
    }

    [Fact]
    public void Each_folder_gives_its_own_sign_in_and_email()
    {
        var root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            foreach (var who in new[] { "one", "two" })
            {
                var dir = Directory.CreateDirectory(Path.Combine(root, who)).FullName;
                File.WriteAllText(Path.Combine(dir, ".credentials.json"), """{"claudeAiOauth":{"accessToken":"t-WHO"}}""".Replace("WHO", who));
                File.WriteAllText(Path.Combine(dir, ".claude.json"), """{"oauthAccount":{"emailAddress":"WHO@example.com"}}""".Replace("WHO", who));
            }

            var p = new ClaudeLimits();

            Assert.Equal("one@example.com", p.CredentialIn(Path.Combine(root, "one"))!.Account);
            Assert.Equal("t-two", p.CredentialIn(Path.Combine(root, "two"))!.Token);
            Assert.Null(p.CredentialIn(root));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
