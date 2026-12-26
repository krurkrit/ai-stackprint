// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Languages;

/// <summary>The whole check: what is wrong with the pull request itself, and each language file.</summary>
internal sealed record CheckResult(IReadOnlyList<string> Errors, IReadOnlyList<FileResult> Files)
{
    public int ErrorCount => Errors.Count + Files.Sum(f => f.Errors.Count);
    public int WarningCount => Files.Sum(f => f.Warnings.Count);
}
