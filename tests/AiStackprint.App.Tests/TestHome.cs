// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Runtime.CompilerServices;

using AiStackprint.Services;

namespace AiStackprint.App.Tests;

/// <summary>
/// Every App test runs on a made-up empty home, never this machine's: a test without <see cref="FakeHome"/>, or a timer or callback that runs after its
/// <see cref="FakeHome"/> is gone, writes its settings, state and caches here (docs/testing.md). Notifications go nowhere (<see cref="QuietNotifier"/>).
/// </summary>
internal static class TestHome
{
    internal static readonly string Root = Path.Combine(Path.GetTempPath(), "sp-app-tests-home");

    [ModuleInitializer]
    internal static void Init()
    {
        PathUtil.UseHome(Root);
        AiStackprint.Ui.Notifier.Current = new QuietNotifier();   // never the real system notifications (tests that check alerts put their own fake)
    }
}
