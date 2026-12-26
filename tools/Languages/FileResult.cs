// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Languages;

/// <summary>What the check found in one language file. Any error fails the pull request.</summary>
internal sealed record FileResult(string Path, LanguageFile? File, int Usable, IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings, IReadOnlyList<TextChange> Changes, IReadOnlyList<string> Missing);
