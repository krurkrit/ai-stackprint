// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>
/// Where the usage widget was left (<see cref="Services.WidgetPlacement"/>): on each axis the side of the work area it is near (Start, Center or End)
/// and its gap from that side, in device-independent units, so it keeps that gap after a resolution, scaling or taskbar change. The screen's
/// work area is in pixels, to find the same screen again.
/// </summary>
public class WidgetPlace
{
    public string AnchorX { get; set; } = "End";
    public string AnchorY { get; set; } = "End";
    public double OffsetX { get; set; }
    public double OffsetY { get; set; }
    public int ScreenX { get; set; }
    public int ScreenY { get; set; }
    public int ScreenWidth { get; set; }
    public int ScreenHeight { get; set; }
}
