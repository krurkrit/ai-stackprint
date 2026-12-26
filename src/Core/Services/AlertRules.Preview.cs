// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>A rule checked with a reading for the rule editor, with no keys, hours or pause: <see cref="Preview"/>.</summary>
public sealed partial class AlertRules
{
    /// <summary>Checks <paramref name="rule"/> with <paramref name="now"/>; every condition and group gets its result, not only those an AND / OR stops at.</summary>
    public static AlertPreview Preview(AlertRule rule, string appId, string app, LimitSnapshot now, IReadOnlyList<LimitReading> history, DateTime nowLocal)
    {
        var checks = new Dictionary<AlertNode, AlertNodeCheck>(ReferenceEqualityComparer.Instance);
        Alert? alert = null;
        if (rule.Event == null && rule.If is { } tree)
        {
            var ctx = new AlertContext(now, history, nowLocal);
            Walk(tree, ctx, checks);
            if (Eval(tree, ctx, "") is { State: State.True, Hit: { } hit })
            {
                alert = Make(rule, appId, app, ctx, hit, $"rule|{rule.Id}|{appId}|preview");
            }
        }

        return new(now.FetchedAt, checks, alert);
    }

    private static bool? Walk(AlertNode n, AlertContext c, Dictionary<AlertNode, AlertNodeCheck> checks)
    {
        if (n.IsGroup)
        {
            var items = n.Items.Select(i => Walk(i, c, checks)).ToList();
            var counted = items.OfType<bool>().ToList();
            bool? met = counted.Count == 0 ? null : n.All != null ? counted.All(b => b) : counted.Any(b => b);
            checks[n] = new(met, n.All != null ? Phrase.Of("rule.check.all") : Phrase.Of("rule.check.any"));
            return met;
        }

        var (state, _) = Condition(n, c, "");
        var m = AlertMeasures.Find(n.Measure);
        var w = c.Window(n.Window);
        Phrase text;
        if (m == null)
        {
            text = Phrase.Of("rule.check.unknown");
        }
        else if (w == null)
        {
            text = n.Window is null or "short" or "long"
                ? Phrase.Of("rule.check.no", ("window", AlertRuleText.WindowInText(n.Window)))
                : Phrase.Of("rule.check.noWindow", ("window", LimitWords.Window(n.Window)));
        }
        else if (m.Value(c, w, n) is { } v)
        {
            text = m.Describe(c, w, n, v);
            if (state == State.False && n.For is > 0 && m.CanLast && Met(n, v).Item1)
            {
                text = Phrase.Of("alert.now.notYet", ("reason", text), ("minutes", n.For.Value));
            }
        }
        else
        {
            text = Phrase.Of("rule.check.notKnown", ("window", LimitWords.Window(w.Name)));
        }

        bool? result = state switch
        {
            State.True => true,
            State.Skip => null,
            _ => false
        };
        checks[n] = new(result, text);
        return result;
    }
}
