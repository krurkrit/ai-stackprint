// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The limit alerts, and <see cref="InTray"/>: the main window was closed and the app goes on in the tray.</summary>
public enum AlertKind { ShortNearlyFull, RunsOutEarly, Reset, UsageLeft, InTray }
