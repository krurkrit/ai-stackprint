// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>Your own tags (<c>tags.json</c>): for each tagged thing's key (<see cref="Services.Tags.Key(Item)"/>), its tags in the order added.</summary>
public sealed class TagSet
{
    public Dictionary<string, List<string>> Items { get; set; } = new(StringComparer.Ordinal);
}
