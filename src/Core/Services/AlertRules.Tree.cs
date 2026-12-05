// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// A rule's conditions as a tree: an AND group is true when all its items are, an OR group when one is (the first, in order). A condition on a
/// window the app does not have is false, or left out of its group (<c>"missing": "skip"</c>); a group with only left-out items is left out too.
/// </summary>
public sealed partial class AlertRules
{
    private enum State { False, True, Skip }

    /// <summary>One condition that is true, with its window and value, for the alert's text.</summary>
    private sealed record Reason(AlertNode Node, IAlertMeasure Measure, LimitWindow Window, double Value);

    /// <summary>
    /// What made a rule true: <paramref name="Branch"/> is the path of the group that was (in an OR group, the item that was true: "1" or "1.0"),
    /// <paramref name="Level"/> the value reached of a condition with several values.
    /// </summary>
    private sealed record Hit(string Branch, double? Level, List<Reason> Why);

    private static (State State, Hit? Hit) Eval(AlertNode n, AlertContext c, string path)
    {
        if (!n.IsGroup)
        {
            return Condition(n, c, path);
        }

        var all = n.All != null;
        var why = new List<Reason>();
        double? level = null;
        var counted = false;
        for (var i = 0; i < n.Items.Count; i++)
        {
            var (state, hit) = Eval(n.Items[i], c, path.Length == 0 ? $"{i}" : $"{path}.{i}");
            if (state == State.Skip)
            {
                continue;
            }

            counted = true;
            if (!all && state == State.True)
            {
                return (State.True, hit);
            }

            if (all && state == State.False)
            {
                return (State.False, null);
            }

            if (all)
            {
                why.AddRange(hit!.Why);
                level ??= hit.Level;
            }
        }

        return !counted ? (State.Skip, null) : all ? (State.True, new Hit(path, level, why)) : (State.False, null);
    }

    private static (State, Hit?) Condition(AlertNode n, AlertContext c, string path)
    {
        if (AlertMeasures.Find(n.Measure) is not { } m)
        {
            return (State.False, null);
        }

        if (c.Window(n.Window) is not { } w)
        {
            return (n.Missing == "skip" ? State.Skip : State.False, null);
        }

        if (m.Value(c, w, n) is not { } v || Met(n, v) is not (true, var level))
        {
            return (State.False, null);
        }

        if (n.For is > 0 && m.CanLast && !Lasted(n, m, c, n.For.Value))
        {
            return (State.False, null);
        }

        return (State.True, new Hit(path, level, [new(n, m, w, v)]));
    }

    /// <summary>Met at or above a value of <see cref="AlertNode.Above"/> and under one of <see cref="AlertNode.Below"/>; with several values, the one reached.</summary>
    private static (bool, double?) Met(AlertNode n, double v)
    {
        double? level = null;
        if (n.Above is { Count: > 0 } above)
        {
            var reached = above.Where(x => v >= x).ToList();
            if (reached.Count == 0)
            {
                return (false, null);
            }

            level = above.Count > 1 ? reached.Max() : null;
        }

        if (n.Below is { Count: > 0 } below)
        {
            var reached = below.Where(x => v < x).ToList();
            if (reached.Count == 0)
            {
                return (false, null);
            }

            level ??= below.Count > 1 ? reached.Min() : null;
        }

        return (true, level);
    }

    /// <summary>Every reading of the last <paramref name="minutes"/> met it, and the earliest of them is at least that old.</summary>
    private static bool Lasted(AlertNode n, IAlertMeasure m, AlertContext c, int minutes)
    {
        var from = c.IndexFrom(c.Now.AddMinutes(-minutes).AddTicks(1)) - 1;   // the last reading at or before the start of the span
        if (from < 0)
        {
            return false;
        }

        for (var i = from; i < c.Readings.Count - 1; i++)
        {
            var past = c.At(i);
            if (past.Window(n.Window) is not { } w || m.Value(past, w, n) is not { } v || !Met(n, v).Item1)
            {
                return false;
            }
        }

        return true;
    }
}
