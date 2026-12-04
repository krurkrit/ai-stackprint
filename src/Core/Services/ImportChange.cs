// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One value an import changes: <paramref name="What"/> is a setting, a model field, an app or a project folder.</summary>
public sealed record ImportChange(DataParts Part, string What, string? Before, string? After);
