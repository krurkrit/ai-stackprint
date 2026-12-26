// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>What an alert rule's condition measures of a window (<see cref="AlertMeasures.All"/>).</summary>
public interface IAlertMeasure
{
    /// <summary>The id in settings.json (<c>"measure"</c>).</summary>
    string Id { get; }

    /// <summary>Its words in a rule's sentence ("over its pace by").</summary>
    Phrase Label { get; }

    /// <summary>It can be required for some minutes (<see cref="AlertNode.For"/>): it is worked out from one reading, not from a forecast.</summary>
    bool CanLast { get; }

    /// <summary>The value now; null when it cannot be told (no reset, no known length, too few readings): the condition is then false.</summary>
    double? Value(AlertContext c, LimitWindow w, AlertNode n);

    /// <summary>The value in words for the alert's text ("Weekly 87%, full about Sat 21:00 at this pace").</summary>
    Phrase Describe(AlertContext c, LimitWindow w, AlertNode n, double value);

    /// <summary>The unit after a value in a rule's sentence ("%", "points", "h", "min": <see cref="AlertRuleText.Value"/>).</summary>
    string Unit(AlertNode n);
}
