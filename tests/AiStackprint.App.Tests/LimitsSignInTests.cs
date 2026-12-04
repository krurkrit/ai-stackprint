// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The "Sign in" button on a live-limits card with no usable sign-in: which states and apps show it.</summary>
public sealed class LimitsSignInTests
{
    private static string[] Texts(string limits, LimitState state)
    {
        var d = new AppDefinition { Id = limits + "-app", Name = "App", Limits = limits };
        var s = new AppState();
        s.Settings.LimitsEnabled = [d.Id];
        var tmp = Path.Combine(Path.GetTempPath(), "sign-in-" + Guid.NewGuid() + ".json");
        var x = new Ctx(s, new Window(), _ => { }, () => { }) { Limits = new LimitsService(() => s.Settings, new LimitHistory(tmp)) };
        x.Limits.Seed(d.Id, new(state, null, null, "No saved sign-in.", false));
        return [.. Ui.Texts(Ui.Show(LimitsView.Card(x, d)))];
    }

    [AvaloniaFact]
    public void Claude_with_no_sign_in_says_Sign_in_and_an_expired_one_says_Sign_in_again()
    {
        Assert.Contains("Sign in", Texts("claude", LimitState.NoSignIn));
        Assert.Contains("Sign in again", Texts("claude", LimitState.Expired));
        Assert.Contains("Sign in again", Texts("codex", LimitState.SignInAgain));
    }

    [AvaloniaFact]
    public void No_button_when_all_is_well_or_the_app_has_no_sign_in_command()
    {
        Assert.DoesNotContain("Sign in", Texts("claude", LimitState.Offline));
        Assert.DoesNotContain("Sign in", Texts("cursor", LimitState.NoSignIn));
    }
}
