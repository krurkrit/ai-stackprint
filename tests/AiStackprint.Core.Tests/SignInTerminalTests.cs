// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class SignInTerminalTests
{
    [Fact]
    public void Windows_opens_a_console_that_stays_open_with_the_program_and_its_fixed_arguments()
    {
        var info = SignInTerminal.Build(@"C:\Program Files\n\claude.cmd", ["auth", "login"], "windows")!;

        Assert.Equal("cmd.exe", Path.GetFileName(info.FileName));
        Assert.Equal("""/k ""C:\Program Files\n\claude.cmd" auth login" """.TrimEnd(), info.Arguments);
        Assert.False(info.UseShellExecute);
    }

    [Fact]
    public void Macos_asks_Terminal_to_run_the_quoted_command()
    {
        var info = SignInTerminal.Build("/opt/it's/claude", ["auth", "login"], "macos")!;

        Assert.Equal("/usr/bin/osascript", info.FileName);
        Assert.Contains("tell application \"Terminal\" to do script", info.ArgumentList[1]);
        Assert.Contains("'auth' 'login'", info.ArgumentList[1]);
        Assert.Contains(@"it'\\''s", info.ArgumentList[1]);   // the quote is closed, escaped and reopened for the shell, then the backslash doubled for AppleScript
    }

    [Fact]
    public void Only_claude_and_codex_have_a_sign_in_command()
    {
        Assert.Equal(["claude", "auth", "login"], new ClaudeLimits().SignIn);
        Assert.Equal(["codex", "login"], new CodexLimits().SignIn);
        Assert.Null(LimitProviders.All.Where(p => p.Id is not ("claude" or "codex")).FirstOrDefault(p => p.SignIn != null));
    }

    [Fact]
    public void A_program_that_is_not_on_PATH_starts_nothing()
    {
        var started = new List<System.Diagnostics.ProcessStartInfo>();
        var old = PathUtil.Launcher;
        PathUtil.Launcher = started.Add;
        try
        {
            Assert.False(SignInTerminal.Start(["no-such-program-for-stackprint", "login"]));
        }
        finally
        {
            PathUtil.Launcher = old;
        }

        Assert.Empty(started);
    }
}
