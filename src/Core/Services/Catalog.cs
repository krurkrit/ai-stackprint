// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>What <see cref="AppCatalog.Read(string)"/> found.</summary>
/// <param name="Defs">Built-in apps, then your custom ones.</param>
/// <param name="Shadowed">Your apps for a tool that is now built in: not used (the built-in wins), offered for removal.</param>
public sealed record Catalog(List<AppDefinition> Defs, List<AppDefinition> Shadowed);
