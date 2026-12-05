// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// One app's limits as the alert rules see them at one reading: the reading, the readings before it (oldest first, this one last), and the paces
/// worked out once per window and shared by every rule (<see cref="Pace"/>).
/// </summary>
public sealed class AlertContext
{
    private readonly Dictionary<string, LimitPace?> _paces = new(StringComparer.Ordinal);

    public AlertContext(LimitSnapshot snapshot, IEnumerable<LimitReading> history, DateTime now)
    {
        Snapshot = snapshot;
        Now = now;
        Readings = [.. history.Where(r => r.At < snapshot.FetchedAt).Append(new LimitReading(snapshot.FetchedAt, snapshot.Windows)).DistinctBy(r => r.At).OrderBy(r => r.At)];
    }

    private AlertContext(LimitSnapshot snapshot, List<LimitReading> readings, DateTime now)
    {
        Snapshot = snapshot;
        Now = now;
        Readings = readings;
    }

    public LimitSnapshot Snapshot { get; }
    public DateTime Now { get; }
    /// <summary>Oldest first; the last is <see cref="Snapshot"/>.</summary>
    public List<LimitReading> Readings { get; }

    /// <summary>The rules as they would have seen the reading at <paramref name="index"/> (for "for M minutes").</summary>
    public AlertContext At(int index)
    {
        var r = Readings[index];
        return new(new LimitSnapshot(Snapshot.Plan, r.Windows, r.At), Readings.GetRange(0, index + 1), r.At);
    }

    /// <summary>The index of the first reading at or after <paramref name="from"/> (<see cref="Readings"/>.Count when none is).</summary>
    public int IndexFrom(DateTime from)
    {
        int lo = 0, hi = Readings.Count;
        while (lo < hi)
        {
            var mid = (lo + hi) / 2;
            if (Readings[mid].At < from)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid;
            }
        }

        return lo;
    }

    /// <summary>
    /// A window by a rule's name for it: "short" is the shortest window of a known length under a day, "long" (or none) the longest of a known length
    /// (<see cref="LimitPacing.Windows"/>), anything else a window's own name. Null when the app has no such window.
    /// </summary>
    public LimitWindow? Window(string? name) => name switch
    {
        "short" => Snapshot.Windows.Where(w => w.ResetsAt != null && LimitPacing.Length(w.Name) is { } l && l < TimeSpan.FromDays(1)).MinBy(w => LimitPacing.Length(w.Name)),
        null or "long" => LimitPacing.Windows(Snapshot).FirstOrDefault() is { } n ? Snapshot.Windows.First(w => w.Name == n) : null,
        _ => Snapshot.Windows.FirstOrDefault(w => w.Name == name)
    };

    /// <summary>The pace of a window (<see cref="LimitPacing.Compute"/>), once per window.</summary>
    public LimitPace? Pace(string window)
    {
        if (!_paces.TryGetValue(window, out var p))
        {
            p = LimitPacing.Compute(Snapshot, Readings, Now, window);
            _paces[window] = p;
        }

        return p;
    }
}
