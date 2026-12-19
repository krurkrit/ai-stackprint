// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Keeps the alert rules within their limits when settings load: at most <see cref="MaxRules"/> rules, <see cref="MaxDepth"/> levels of groups and
/// <see cref="MaxConditions"/> conditions each; conditions with an unknown measure are left out, and a rule left with nothing to check is dropped.
/// </summary>
public static partial class AlertRuleCheck
{
    public const int MaxRules = 20, MaxDepth = 3, MaxConditions = 8;
    public const string ResetsEvent = "resets";
    /// <summary>A project's instruction files (one start folder's chain) reach <see cref="AlertRule.Percent"/> of an app's limit (<see cref="ContextAlerts"/>).</summary>
    public const string InstructionsEvent = "instructions";
    public const int DefaultPercent = 80;
    /// <summary>The estimated cost of the day or the month (<see cref="AlertRule.Window"/>) reaches <see cref="AlertRule.Amount"/> (<see cref="SpendAlerts"/>).</summary>
    public const string SpendEvent = "spend";
    /// <summary>An app's live limits stop because its saved sign-in expired or was refused (<see cref="SignInAlerts"/>).</summary>
    public const string SignInEvent = "signIn";
    public const decimal DefaultAmount = 20, MaxAmount = 1_000_000;

    public static List<AlertRule> Clean(List<AlertRule>? rules)
    {
        var kept = new List<AlertRule>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in rules ?? [])
        {
            if (kept.Count == MaxRules)
            {
                break;
            }

            if (r.Event != null)
            {
                if (r.Event is not (ResetsEvent or InstructionsEvent or SpendEvent or SignInEvent))
                {
                    continue;
                }

                r.If = null;
                if (r.Event == SpendEvent)
                {
                    r.Window = r.Window == SpendAlerts.Month ? SpendAlerts.Month : SpendAlerts.Day;
                    r.Amount = Math.Clamp(r.Amount ?? DefaultAmount, 1, MaxAmount);
                }

                if (r.Event == SignInEvent)
                {
                    r.Window = null;
                }

                if (r.Event == InstructionsEvent)
                {
                    r.Window = null;
                    r.Percent = Math.Clamp(r.Percent ?? DefaultPercent, 1, 100);
                }
            }
            else if (r.If is not { } root || Clean(root, 1) is not { } tree || Count(tree) > MaxConditions)
            {
                continue;
            }
            else
            {
                r.If = tree;
            }

            if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id))
            {
                r.Id = NewId();
                ids.Add(r.Id);
            }

            kept.Add(r);
        }

        return kept;
    }

    /// <summary>A new rule id: "r" and 6 hex digits.</summary>
    public static string NewId() => "r" + Guid.NewGuid().ToString("N")[..6];

    /// <summary>The conditions in a tree.</summary>
    public static int Count(AlertNode n) => n.IsGroup ? n.Items.Sum(Count) : 1;

    private static AlertNode? Clean(AlertNode n, int depth)
    {
        if (!n.IsGroup)
        {
            return AlertMeasures.Find(n.Measure) != null && (n.Above is { Count: > 0 } || n.Below is { Count: > 0 }) ? n : null;
        }

        if (depth > MaxDepth)
        {
            return null;
        }

        var items = n.Items.Select(i => Clean(i, depth + 1)).OfType<AlertNode>().ToList();
        if (items.Count == 0)
        {
            return null;
        }

        return n.All != null ? new AlertNode { All = items } : new AlertNode { Any = items };
    }
}
