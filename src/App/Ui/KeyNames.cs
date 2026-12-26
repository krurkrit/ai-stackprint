// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>What the Keys and sign-in table calls the ways to sign in and the states of <see cref="KeyScan"/>.</summary>
internal static class KeyNames
{
    public static string How(string how) => how switch
    {
        "subscription" => T.Get("keys.how.subscription"),
        "key" => T.Get("keys.how.key"),
        "cloud" => T.Get("keys.how.cloud"),
        "store" => T.Get("keys.how.store"),
        _ => how
    };

    public static string State(string state) => state switch
    {
        KeyScan.SignedIn => T.Get("keys.state.signedIn"),
        KeyScan.Set => T.Get("keys.state.set"),
        KeyScan.SetTwice => T.Get("keys.state.twice"),
        KeyScan.PlainText => T.Get("keys.state.plain"),
        KeyScan.NotRead => T.Get("keys.state.notRead"),
        KeyScan.NotSet => T.Get("keys.state.notSet"),
        _ => state
    };
}
