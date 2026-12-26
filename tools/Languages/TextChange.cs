// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Languages;

/// <summary>A text a pull request adds, changes (<paramref name="Before"/> is there) or takes away (<paramref name="Now"/> is null).</summary>
internal sealed record TextChange(string Id, bool Safety, LanguageText? English, LanguageText? Before, LanguageText? Now);
