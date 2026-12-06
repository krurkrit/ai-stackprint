// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The band between a kind and a level (where those items live); its width is <see cref="Count"/>.</summary>
/// <param name="Kind">One of <see cref="AppToolkit.Kinds"/>' keys.</param>
/// <param name="Level">One of <see cref="AppToolkit.Levels"/>' keys: System, Local, Project or User.</param>
public record ToolkitPlace(string Kind, string Level, int Count);
