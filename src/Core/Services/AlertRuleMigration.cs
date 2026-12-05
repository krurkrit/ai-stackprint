// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Nodes;

namespace AiStackprint.Services;

/// <summary>
/// Turns the alert thresholds of earlier versions (<c>alertShortAt</c>, <c>alertEarlyHours</c>, <c>alertReset</c>, <c>alertLeftHours</c>, <c>alertLeftPercent</c>)
/// into the default rules once, and drops the old keys: the short percents become rule "short"'s, the hours rule "early"'s, the switch rule "reset"'s;
/// "usage left" has no place in the new rule and is dropped.
/// </summary>
internal static class AlertRuleMigration
{
    private static readonly string[] _old = ["alertShortAt", "alertEarlyHours", "alertReset", "alertLeftHours", "alertLeftPercent"];

    public static void Apply(JsonObject mine, JsonObject defaults)
    {
        if (!_old.Any(mine.ContainsKey))
        {
            return;
        }

        if (!mine.ContainsKey("alertRules") && defaults["alertRules"]?.DeepClone() is JsonArray rules)
        {
            var changed = false;
            if (mine["alertShortAt"] is JsonArray at && Rule(rules, "short") is { } shortRule)
            {
                var values = at.Select(v => v?.GetValueKind() == System.Text.Json.JsonValueKind.Number ? v.GetValue<double>() : 0).Where(v => v is > 0 and <= 100).ToList();
                if (values.Count == 0)
                {
                    shortRule["on"] = false;
                }
                else
                {
                    First(shortRule)!["above"] = new JsonArray([.. values.Select(v => (JsonNode)v)]);
                }

                changed = true;
            }

            if (mine["alertEarlyHours"] is JsonValue eh && eh.TryGetValue<double>(out var hours) && Rule(rules, "early") is { } early)
            {
                if (hours <= 0)
                {
                    early["on"] = false;
                }
                else
                {
                    First(early)!["above"] = hours;
                }

                changed = true;
            }

            if (mine["alertReset"] is JsonValue r && r.TryGetValue<bool>(out var on) && !on && Rule(rules, "reset") is { } reset)
            {
                reset["on"] = false;
                changed = true;
            }

            if (changed)
            {
                mine["alertRules"] = rules;
            }
        }

        foreach (var k in _old)
        {
            mine.Remove(k);
        }
    }

    private static JsonObject? Rule(JsonArray rules, string id) => rules.OfType<JsonObject>().FirstOrDefault(r => r["id"]?.GetValue<string>() == id);

    /// <summary>The first condition of the rule's group.</summary>
    private static JsonObject? First(JsonObject rule) => (rule["if"]?["all"] as JsonArray)?.FirstOrDefault() as JsonObject;
}
