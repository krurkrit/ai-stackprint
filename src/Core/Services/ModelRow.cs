// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A model on the Models page: its values in use, which of them are yours, and whether you added it.</summary>
/// <param name="Values">The values in use by field path (<see cref="ModelCatalog.Fields"/>); missing = unknown.</param>
/// <param name="Data">The model data's own values (empty for a model you added).</param>
/// <param name="Changed">Field paths where your value is used instead of the data's.</param>
public sealed record ModelRow(string Key, string Provider, IReadOnlyDictionary<string, string> Values, IReadOnlyDictionary<string, string> Data, IReadOnlySet<string> Changed, bool Added);
