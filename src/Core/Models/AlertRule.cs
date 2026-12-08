// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>
/// One alert rule (settings.json <c>alertRules</c>, defaults in default/settings.json): when its conditions (<see cref="If"/>) are true for an app, or its
/// <see cref="Event"/> happens, an alert is sent once per <see cref="Once"/>. Checked by <see cref="Services.AlertRules"/>.
/// </summary>
public sealed class AlertRule
{
    /// <summary>Kept when the rule is edited, so a rule does not alert again in a window it already alerted in. The default rules' ids pick their texts.</summary>
    public string Id { get; set; } = "";
    public bool On { get; set; } = true;
    /// <summary>The alert's title after the app's name.</summary>
    public string Name { get; set; } = "";
    /// <summary>An app id, or "*" for every app.</summary>
    public string App { get; set; } = "*";
    /// <summary>For a rule of one app: the id of the "*" rule it replaces for that app.</summary>
    public string? Overrides { get; set; }
    /// <summary>What re-arms the rule: a window ("short", "long" or its name; its reset), "day", or "again" (the conditions were false for 30 minutes).</summary>
    public string Once { get; set; } = "long";
    /// <summary>The conditions: a group (<see cref="AlertNode.All"/> or <see cref="AlertNode.Any"/>) or one condition. Null for an event.</summary>
    public AlertNode? If { get; set; }
    /// <summary>"resets": the window (<see cref="Window"/>) reset since the last reading. Null for a rule with conditions.</summary>
    public string? Event { get; set; }
    public string? Window { get; set; }
    /// <summary>For the "instructions" event: the share of an app's limit (1 to 100) at which a project's instruction files alert; null: 80.</summary>
    public int? Percent { get; set; }
    /// <summary>For the "spend" event: the estimated cost in US dollars; its period is <see cref="Window"/> ("day" or "month").</summary>
    public decimal? Amount { get; set; }
    /// <summary>For the "spend" event: only the cost in the project of this folder name; null: all projects.</summary>
    public string? Project { get; set; }
    /// <summary>Plain text shown under the alert's text.</summary>
    public string? Note { get; set; }
    public bool Sound { get; set; } = true;
    /// <summary>This rule's own active hours; null: the ones of all alerts (<see cref="Settings.AlertHours"/>).</summary>
    public AlertHours? Hours { get; set; }
}
