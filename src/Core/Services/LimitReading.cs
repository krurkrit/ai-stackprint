// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One reading of an app's limit windows, at the time it was taken (local time).</summary>
public record LimitReading(DateTime At, List<LimitWindow> Windows);
