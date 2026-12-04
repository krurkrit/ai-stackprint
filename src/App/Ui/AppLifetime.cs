// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>What <see cref="AppHost"/> needs of the desktop lifetime (Avalonia's own interface cannot be implemented, so tests give a fake of this one).</summary>
internal interface IAppLifetime
{
    ShutdownMode ShutdownMode { get; set; }
    Window? MainWindow { get; set; }
    void Shutdown();
}
