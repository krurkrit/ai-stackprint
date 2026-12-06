// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public class ProjectAppsTests
{
    private static AppState State()
    {
        var s = new AppState();
        s.Settings.ProjectApps = ["claude-code", "codex-cli"];
        s.Defs = [.. AppCatalog.Read(Path.Combine(Path.GetTempPath(), "none-" + Guid.NewGuid(), "apps.json")).Defs.Where(d => d.Id is "claude-code" or "codex-cli" or "cursor" or "shared-agents")];
        return s;
    }

    [Fact]
    public void A_project_without_its_own_choice_uses_the_setting()
    {
        var s = State();
        Assert.Equal(["claude-code", "codex-cli"], ProjectApps.For(s, "/p").Order());
        s.ProjectApps["/p"] = ["cursor"];
        Assert.Equal(["cursor"], ProjectApps.For(s, "/p"));
        Assert.Equal(["claude-code", "codex-cli"], ProjectApps.For(s, "/other").Order());
    }

    [Theory]
    [InlineData("claude-code", true)]
    [InlineData("cursor", false)]
    [InlineData("shared-agents", true)]   // ~/.agents is read by several apps
    [InlineData("", true)]
    [InlineData(null, true)]
    public void Only_the_chosen_apps_and_shared_folders_belong(string? app, bool uses)
    {
        var s = State();
        Assert.Equal(uses, ProjectApps.Uses(ProjectApps.For(s, "/p"), app, s));
    }

    [Fact]
    public void Installed_and_chosen_apps_are_offered_by_name_never_a_shared_folder()
    {
        var apps = new[]
        {
            new AppInfo("cursor", "Cursor", "editor", null, true, null), new AppInfo("codex-cli", "Codex CLI", "agent", null, false, null),
            new AppInfo("amp", "Amp", "agent", null, false, null), new AppInfo("shared-agents", "Shared agents", "shared", null, true, null),
            new AppInfo("claude-code", "Claude Code", "agent", null, true, null)
        };
        Assert.Equal(["Claude Code", "Codex CLI", "Cursor"], ProjectApps.Offered(apps, new HashSet<string> { "codex-cli" }).Select(a => a.Name));
    }
}
