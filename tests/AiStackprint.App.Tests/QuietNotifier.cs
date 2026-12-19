// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

namespace AiStackprint.App.Tests;

/// <summary>
/// The notifier every App test starts with (<see cref="TestHome.Init"/>): it registers nothing and shows nothing, so a test never writes the Windows app id
/// or link, and never puts a notification on this computer's screen while the app itself is closed.
/// </summary>
internal sealed class QuietNotifier : INotifier
{
    public void Register(bool on)
    {
        // nothing: the real one writes HKCU entries
    }

    public void Show(Alert a)
    {
        // nothing: the real one shows a system notification
    }
}
