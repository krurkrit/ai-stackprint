// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace AiStackprint.Ui;

/// <summary>The real desktop lifetime.</summary>
internal sealed class DesktopLifetime(IClassicDesktopStyleApplicationLifetime d) : IAppLifetime
{
    public ShutdownMode ShutdownMode { get => d.ShutdownMode; set => d.ShutdownMode = value; }
    public Window? MainWindow { get => d.MainWindow; set => d.MainWindow = value; }

    public void Shutdown() => d.Shutdown();
}
