// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>A run of text in one style, or (with <see cref="Image"/> set) an image; <see cref="Url"/> is where a click goes.</summary>
public sealed record MdRun(string Text, bool Bold = false, bool Italic = false, bool Code = false, bool Strike = false, string? Url = null, MdImage? Image = null);
