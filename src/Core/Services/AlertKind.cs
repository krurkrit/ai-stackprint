// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// The default alert rules' alerts, <see cref="Rule"/> (any other rule) and <see cref="InTray"/>: the main window was closed and the app goes on in the tray.
/// </summary>
public enum AlertKind { ShortNearlyFull, RunsOutEarly, Reset, UsageLeft, InTray, Rule }
