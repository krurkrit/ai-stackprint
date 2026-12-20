// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>
/// How one text step (Tiny, Small, Subtitle, Title, Page title, Big numbers) gets its size: <see cref="FontMode.Link"/> (also no rule) keeps its ratio to Body,
/// <see cref="FontMode.Adjust"/> is Body plus <see cref="Value"/> px, <see cref="FontMode.Set"/> is <see cref="Value"/> px.
/// </summary>
public sealed class TextSizeRule
{
    public FontMode Mode { get; set; } = FontMode.Link;
    public double Value { get; set; }
}
