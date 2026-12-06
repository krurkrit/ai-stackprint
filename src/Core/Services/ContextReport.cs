// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Unit">"bytes" (Codex counts bytes) or "characters".</param>
/// <param name="Limit">The app's limit for always-loaded instructions in that unit, or a warning threshold; null when none is documented.</param>
public record ContextReport(string AppId, string Unit, long? Limit, string? LimitNote, List<ContextFile> Files, List<Finding> Findings)
{
    /// <summary>Size of what loads at the start of every session and counts toward the limit, in <see cref="Unit"/>.</summary>
    public long AlwaysTotal => Files.Where(f => f.Counted && f.Load is LoadWhen.Always or LoadWhen.Imported).Sum(Measure);
    public long Measure(ContextFile f) => f.Kept ?? Full(f);

    /// <summary>
    /// What the launch files would take with nothing cut for the limit: over the limit when an app cuts at it (Codex), so a cut chain shows as over,
    /// not as exactly full.
    /// </summary>
    public long Wanted => Files.Where(f => f.Counted && f.Load is LoadWhen.Always or LoadWhen.Imported).Sum(Wants);

    /// <summary>What <paramref name="f"/> would take with nothing cut for the limit.</summary>
    public long Wants(ContextFile f) => f.Cut ? Full(f) : Measure(f);

    private long Full(ContextFile f) => Unit == "bytes" ? f.Bytes : f.Chars;

    /// <summary>
    /// Where in <paramref name="f"/> the launch files go over the limit, in <see cref="Unit"/> from the file's start: what comes after is cut
    /// (Codex) or over what the app allows (Claude Code). Null when the file is not counted or ends within the limit.
    /// </summary>
    public long? OverFrom(ContextFile f)
    {
        if (Limit is not { } limit || !f.Counted || f.Load is not (LoadWhen.Always or LoadWhen.Imported))
        {
            return null;
        }

        long before = 0;
        foreach (var o in Files.Where(o => o.Counted && o.Load is LoadWhen.Always or LoadWhen.Imported))
        {
            if (ReferenceEquals(o, f) || o == f)
            {
                var from = Math.Max(0, limit - before);
                return from < Full(f) ? from : null;
            }

            before += Measure(o);
        }

        return null;
    }

    /// <summary>The character offset in <paramref name="text"/> of <paramref name="units"/> of this report's <see cref="Unit"/> (bytes count as UTF-8).</summary>
    public int CharOffset(string text, long units)
    {
        if (Unit != "bytes")
        {
            return (int)Math.Min(units, text.Length);
        }

        long bytes = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var n = char.IsHighSurrogate(text[i]) && i + 1 < text.Length ? 4 : System.Text.Encoding.UTF8.GetByteCount(text.AsSpan(i, 1));
            if (bytes + n > units)
            {
                return i;
            }

            bytes += n;
            if (n == 4)
            {
                i++;
            }
        }

        return text.Length;
    }
}
