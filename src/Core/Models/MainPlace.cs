// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>
/// Where the main window was left: its place on the screen like the widget's (<see cref="WidgetPlace"/>), its size when neither maximized nor
/// full screen (device-independent units), and whether it was one of those.
/// </summary>
public class MainPlace : WidgetPlace
{
    public double Width { get; set; }
    public double Height { get; set; }
    public bool Maximized { get; set; }
    public bool FullScreen { get; set; }
}
