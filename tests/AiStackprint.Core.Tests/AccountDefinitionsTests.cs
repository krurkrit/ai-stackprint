// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>An account's definition: the app's own paths, read in the account's folder; and the folders offered as accounts.</summary>
[Collection("Environment")]
public sealed class AccountDefinitionsTests : IDisposable
{
    private readonly string _home = Directory.CreateTempSubdirectory("accounts-").FullName;
    private readonly List<AppDefinition> _defs = AppCatalog.BuiltIn();

    public AccountDefinitionsTests() => PathUtil.UseHome(_home);

    public void Dispose()
    {
        PathUtil.UseHome(TestHome.Root);
        Directory.Delete(_home, true);
    }

    private AppDefinition Claude => _defs.Single(d => d.Id == "claude-code");

    private string Write(string rel, string text)
    {
        var path = Path.Combine(_home, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        return path;
    }

    private Settings Work(bool usage = true)
    {
        var s = SettingsStore.Defaults();
        s.LimitAccounts.Add(new("claude-code", "work", Path.Combine(_home, ".claude-work"), usage));
        return s;
    }

    [Fact]
    public void Every_user_path_of_the_app_moves_and_no_other()
    {
        var folder = Path.Combine(_home, ".claude-work");
        var def = LimitAccounts.Definitions(_defs, Work()).Single();

        Assert.NotEmpty(def.Skills);
        Assert.NotEmpty(def.Logs);
        Assert.All(def.Skills.Select(k => k.Path).Concat(def.Configs.Select(c => c.Path)).Concat(def.Commands.Select(c => c.Path)).Concat(def.Agents.Select(a => a.Path)).Concat(def.Logs.Select(l => l.Path)),
            p => Assert.StartsWith(folder, p, StringComparison.Ordinal));
        Assert.Contains(Path.Combine(folder, ".claude.json"), def.Configs.Select(c => c.Path));
        Assert.Null(def.PluginCommands);   // the app's CLI would change the default account
        Assert.Empty(LimitAccounts.Definitions(_defs, Work(usage: false)).Single().Logs);
    }

    [Fact]
    public void A_scan_keeps_each_accounts_items_apart_and_lists_the_app_once()
    {
        Write(".claude/skills/own/SKILL.md", "---\nname: own\ndescription: d\n---\n");
        Write(".claude-work/skills/other/SKILL.md", "---\nname: other\ndescription: d\n---\n");

        var r = Scanner.Collect(LimitAccounts.With([Claude], Work()), []);

        Assert.Equal("claude-code", Assert.Single(r.Apps).Id);
        Assert.Equal(("claude-code", null), r.Items.Where(i => i.Name == "own").Select(i => (i.App, i.Account)).Single());
        Assert.Equal(("claude-code@work", "work"), r.Items.Where(i => i.Name == "other").Select(i => (i.App, i.Account)).Single());
    }

    [Fact]
    public void A_folder_beside_the_apps_own_is_offered_until_added_or_declined()
    {
        Write(".claude/settings.json", "{}");
        var work = Path.GetDirectoryName(Write(".claude-work/settings.json", "{}"))!;
        Write(".claude-notes/readme.txt", "not an account");

        Assert.Equal(("claude-code", work), LimitAccounts.Found(_defs, SettingsStore.Defaults(), []).Select(f => (f.App.Id, f.Folder)).Single());
        Assert.Empty(LimitAccounts.Found(_defs, SettingsStore.Defaults(), [work]));
        Assert.Empty(LimitAccounts.Found(_defs, Work(), []));
    }

    [Fact]
    public void Renaming_keeps_the_id_and_removing_takes_its_rules_along()
    {
        var s = Work();
        const string Id = "claude-code@work";
        s.LimitsEnabled.Add(Id);
        s.AlertRules = [new AlertRule { App = Id }, new AlertRule { App = "claude-code" }];

        LimitAccounts.Change(s, Id, a => a with { Label = "Acme" });

        var def = LimitAccounts.Definitions(_defs, s).Single();
        Assert.Equal((Id, "Claude Code · Acme"), (def.Id, def.Name));
        LimitAccounts.Remove(s, Id);
        Assert.Equal("claude-code", Assert.Single(s.AlertRules).App);
    }

    [Theory]
    [InlineData("claude-code@work", "claude-code")]
    [InlineData("claude-code", "claude-code")]
    public void The_app_of_an_id(string id, string app) => Assert.Equal(app, LimitAccounts.AppOf(id));
}
