// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The band between an app and a kind; its width is <see cref="Count"/>.</summary>
/// <param name="AppIndex">Index in <see cref="AppToolkit.Apps"/>.</param>
/// <param name="Kind">One of <see cref="AppToolkit.Kinds"/>' keys.</param>
public record ToolkitRibbon(int AppIndex, string Kind, int Count);
