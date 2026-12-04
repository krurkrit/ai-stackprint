// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Unit">"bytes" (Codex counts bytes) or "characters".</param>
/// <param name="Limit">The app's limit for always-loaded instructions in that unit, or a warning threshold; null when none is documented.</param>
public record ContextReport(string AppId, string Unit, long? Limit, string? LimitNote, List<ContextFile> Files, List<Finding> Findings)
{
    /// <summary>Size of what loads at the start of every session and counts toward the limit, in <see cref="Unit"/>.</summary>
    public long AlwaysTotal => Files.Where(f => f.Counted && f.Load is LoadWhen.Always or LoadWhen.Imported).Sum(Measure);
    public long Measure(ContextFile f) => f.Kept ?? (Unit == "bytes" ? f.Bytes : f.Chars);
}
