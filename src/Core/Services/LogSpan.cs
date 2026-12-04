// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// The part of a log that is shown: bytes <see cref="From"/> to <see cref="To"/> of its <see cref="Parts"/> read one after the other (oldest first; one file,
/// or the numbered parts of a text log, <see cref="LogParts"/>). Both ends are at the start of a line, and the start of each part counts as one.
/// </summary>
public sealed record LogSpan(IReadOnlyList<string> Parts, IReadOnlyList<long> Sizes, long From, long To)
{
    public long Total => Sizes.Sum();
    public bool AtStart => From <= 0;
    public bool AtEnd => To >= Total;

    /// <summary>Some of the log is not in the span.</summary>
    public bool Cut => !AtStart || !AtEnd;

    /// <summary>Byte where part <paramref name="i"/> starts.</summary>
    public long PartStart(int i) => Sizes.Take(i).Sum();

    /// <summary>The part a byte is in (the last part for the end).</summary>
    public int PartOf(long at)
    {
        long start = 0;
        for (var i = 0; i < Sizes.Count; i++)
        {
            if (at < start + Sizes[i])
            {
                return i;
            }

            start += Sizes[i];
        }

        return Sizes.Count - 1;
    }
}
