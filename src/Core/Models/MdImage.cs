// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>An image in Markdown: its text, where it is, and where a click on it goes.</summary>
public sealed record MdImage(string Alt, string Source, string? Link);
