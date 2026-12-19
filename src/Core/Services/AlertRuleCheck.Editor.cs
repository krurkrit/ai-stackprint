// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>For the rule editor: a copy to edit, why a rule cannot be saved (<see cref="Problem(AlertRule)"/>), and the tree tidied on save (<see cref="Simplify"/>).</summary>
public static partial class AlertRuleCheck
{
    public const int MaxNote = 80, MaxFor = 120;

    /// <summary>The built-in rules, whose ids pick their own alert texts.</summary>
    public static readonly string[] DefaultIds = ["short", "early", "left", "reset"];

    /// <summary>Measures whose condition may list several values (one alert per value reached).</summary>
    private static readonly string[] _several = ["used", "elapsed"];

    /// <summary>A deep copy: the editor changes it, and the rule in settings only on Save.</summary>
    public static AlertRule Copy(AlertRule r) => JsonSerializer.Deserialize<AlertRule>(JsonSerializer.Serialize(r))!;

    /// <summary>
    /// The rule "Alert me…" on an app's limits card starts from: for that app, its shortest window (of <paramref name="windows"/>, by known length; else the short
    /// window) used above 80 %, once per that window. Not saved until the dialog's Save.
    /// </summary>
    public static AlertRule ForApp(string appId, IEnumerable<string> windows)
    {
        var shortest = windows.Select(w => (Name: w, Length: LimitPacing.Length(w))).Where(w => w.Length != null).OrderBy(w => w.Length).Select(w => w.Name).FirstOrDefault() ?? "short";
        return new AlertRule
        {
            Id = "",
            Name = "",
            App = appId,
            Once = shortest,
            If = new AlertNode { All = [new AlertNode { Measure = "used", Window = shortest, Above = [80] }] }
        };
    }

    /// <summary>Why the rule cannot be saved as it is, in a sentence; null when it can.</summary>
    public static string? Problem(AlertRule r)
    {
        if ((r.Note?.Length ?? 0) > MaxNote)
        {
            return $"The note is longer than {MaxNote} characters.";
        }

        if (r.Event != null)
        {
            return r.Event switch
            {
                ResetsEvent or SignInEvent => null,
                InstructionsEvent => r.Percent is null or (>= 1 and <= 100) ? null : "The share of the limit is 1% to 100%.",
                SpendEvent => r.Amount is >= 1 and <= MaxAmount ? null : "The amount is $1 to $1,000,000.",
                _ => "This event is not known."
            };
        }

        if (r.If is not { } tree || Count(tree) == 0)
        {
            return "Add a condition.";
        }

        if (Count(tree) > MaxConditions)
        {
            return $"A rule has {MaxConditions} conditions at most.";
        }

        return Problem(tree, 1);
    }

    private static string? Problem(AlertNode n, int depth)
    {
        if (n.IsGroup)
        {
            return depth > MaxDepth ? $"Groups go {MaxDepth} levels deep at most."
                : n.Items.Count == 0 ? "A group is empty: add a condition to it, or remove it."
                : n.Items.Select(i => Problem(i, depth + 1)).FirstOrDefault(p => p != null);
        }

        var values = (n.Above ?? []).Concat(n.Below ?? []).ToList();
        var percent = AlertMeasures.Find(n.Measure)?.Unit(n) == "%" && n.Measure != "overPace";
        return AlertMeasures.Find(n.Measure) == null ? "Pick what a condition measures."
            : values.Count == 0 ? "Each condition needs a value: a number, or numbers with commas."
            : values.Any(v => double.IsNaN(v) || v < 0) ? "Values cannot be negative."
            : percent && values.Any(v => v > 100) ? "A percent is 100 at most."
            : values.Count > 1 && !_several.Contains(n.Measure) ? "Only \"used\" and \"time passed\" take several values."
            : n.For is < 0 or > MaxFor ? $"\"For\" is 0 to {MaxFor} minutes."
            : null;
    }

    /// <summary>The tree as saved: empty groups dropped, a group of one item replaced by that item.</summary>
    public static AlertNode? Simplify(AlertNode n)
    {
        if (!n.IsGroup)
        {
            return n;
        }

        var items = n.Items.Select(Simplify).OfType<AlertNode>().ToList();
        return items.Count switch
        {
            0 => null,
            1 => items[0],
            _ => n.All != null ? new AlertNode { All = items } : new AlertNode { Any = items }
        };
    }

    /// <summary>
    /// Puts a rule from the editor in the list (<paramref name="original"/> null: a new one, at the end). An "all apps" rule given one app becomes a
    /// copy for that app that replaces it there (<see cref="AlertRule.Overrides"/>; an earlier copy for that app is updated); the original stays for the others.
    /// </summary>
    public static void Put(List<AlertRule> rules, AlertRule? original, AlertRule edited)
    {
        edited.If = edited.Event == null && edited.If is { } tree ? Simplify(tree) : null;
        if (edited.App == AlertRules.AllApps)
        {
            edited.Overrides = null;
        }

        var at = original == null ? -1 : rules.IndexOf(original);
        if (at < 0)
        {
            if (string.IsNullOrEmpty(edited.Id) || rules.Any(r => r.Id == edited.Id))
            {
                edited.Id = NewId();
            }

            rules.Add(edited);
            return;
        }

        // A spend rule of all apps is their total, so one given an app is changed, not copied
        if (original!.App == AlertRules.AllApps && edited.App != AlertRules.AllApps && edited.Event != SpendEvent)
        {
            var copy = rules.FindIndex(r => r.App == edited.App && r.Overrides == original.Id);
            edited.Id = copy >= 0 ? rules[copy].Id : NewId();
            edited.Overrides = original.Id;
            if (copy >= 0)
            {
                rules[copy] = edited;
            }
            else
            {
                rules.Insert(at + 1, edited);
            }

            return;
        }

        rules[at] = edited;
    }
}
