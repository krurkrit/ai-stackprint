// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace AiStackprint.Models;

/// <summary>
/// A group of an alert rule's conditions (<see cref="All"/>: AND, <see cref="Any"/>: OR; one operator per group, groups nest), or one condition:
/// a <see cref="Measure"/> of a <see cref="Window"/> at or above (<see cref="Above"/>) or under (<see cref="Below"/>) a value, for at least <see cref="For"/> minutes.
/// </summary>
public sealed class AlertNode
{
    public List<AlertNode>? All { get; set; }
    public List<AlertNode>? Any { get; set; }

    /// <summary>A measure id (<see cref="Services.AlertMeasures"/>).</summary>
    public string? Measure { get; set; }
    /// <summary>"short" (the shortest window under a day), "long" (the longest window), or a window's name ("5-hour", "Weekly").</summary>
    public string? Window { get; set; }
    /// <summary>Met at or above a value; several values alert once each (the highest reached).</summary>
    [JsonConverter(typeof(NumberListConverter))]
    public List<double>? Above { get; set; }
    /// <summary>Met under a value; several values alert once each (the lowest reached).</summary>
    [JsonConverter(typeof(NumberListConverter))]
    public List<double>? Below { get; set; }
    /// <summary>"points" or "%" for overPace; "%" or "h" for elapsed.</summary>
    public string? Unit { get; set; }
    /// <summary>Minutes every reading must have met it (used, overPace, fullIn).</summary>
    public int? For { get; set; }
    /// <summary>"skip": left out of its group for an app without the window; otherwise such a condition is false.</summary>
    public string? Missing { get; set; }

    [JsonIgnore]
    public bool IsGroup => All != null || Any != null;

    [JsonIgnore]
    public List<AlertNode> Items => All ?? Any ?? [];
}
