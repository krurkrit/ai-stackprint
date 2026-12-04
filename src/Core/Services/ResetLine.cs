// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// The even pace to one reset's expiry: 0 % at <paramref name="From"/> (the start of the weekly window it expires in) to 100 % at the expiry.
/// <paramref name="PerDay"/> is what you must use each day to be at the cap by then (from now when the expiry is in the current window, else from the weekly reset).
/// </summary>
public record ResetLine(LimitReset Reset, DateTime From, double PerDay, bool InThisWindow);
