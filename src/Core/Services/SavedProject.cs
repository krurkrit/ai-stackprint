// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A project folder in the list, in the order it was added.</summary>
/// <param name="Path">Full path on this machine.</param>
/// <param name="Added">When it was added (UTC); kept when the folder is relocated.</param>
/// <param name="Apps">The AI apps used in it (app ids), chosen when it was added; null: the <c>projectApps</c> setting (a project saved before it could choose).</param>
public sealed record SavedProject(string Path, DateTime Added, IReadOnlyList<string>? Apps = null);
