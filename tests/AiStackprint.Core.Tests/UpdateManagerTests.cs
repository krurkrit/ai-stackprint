// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class UpdateManagerTests
{
    private static AppDefinition App(string? npm, params string[] command) => new() { Id = "a", Name = "A", Update = new AppUpdate { Npm = npm, Command = [.. command] } };

    private static UpdateItem Item(string? via) => new("App", "pkg", "A", "a", "1.0.0", "1.1.0", UpdateStatus.Available) { Via = via };

    [Fact]
    public void An_apps_own_command_wins_and_a_global_npm_package_is_updated_with_npm()
    {
        Assert.Equal(["claude", "update"], UpdateManager.Command(App("@anthropic-ai/claude-code", "claude", "update"), Item(null)));
        Assert.Equal(["npm", "install", "-g", "@google/gemini-cli@latest"], UpdateManager.Command(App("@google/gemini-cli"), Item("npm")));
        Assert.Equal("npm install -g @google/gemini-cli@latest", UpdateManager.Show(UpdateManager.Command(App("@google/gemini-cli"), Item("npm"))!));
    }

    [Fact]
    public void An_install_it_does_not_drive_has_no_command()
    {
        Assert.Null(UpdateManager.Command(App("@openai/codex"), Item(null)));   // a native install and no command of its own
        Assert.Null(UpdateManager.Command(new AppDefinition { Id = "a" }, Item("npm")));   // no update block
    }

    [Fact]
    public void The_command_comes_from_the_definition_never_from_the_saved_result()
    {
        // A saved report cannot name a program or a package: the item only says "npm" or not
        var tampered = Item("npm") with { Id = "evil; rm -rf /", Source = Phrase.Raw("npm package evil") };

        Assert.Equal(["npm", "install", "-g", "@google/gemini-cli@latest"], UpdateManager.Command(App("@google/gemini-cli"), tampered));
        Assert.Null(UpdateManager.Command(App("bad name"), Item("npm")));          // a package name outside npm's form
        Assert.Null(UpdateManager.Command(App(null, "rm -rf", "x"), Item(null)));  // a program name with a space
    }

    [Fact]
    public async Task A_command_runs_without_a_shell_and_returns_its_exit_code_and_output()
    {
        var (code, output) = await UpdateManager.Run(["dotnet", "--version"]);

        Assert.Equal(0, code);
        Assert.Matches(@"^\d+\.\d+", output.English);
        await Assert.ThrowsAsync<SaidException>(() => UpdateManager.Run(["definitely-not-a-program-xyz"]));
    }
}
