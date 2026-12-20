// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>One step of the type scale a user can size (Settings › Appearance › Fonts › Text sizes).</summary>
/// <param name="Key">The key in <see cref="Settings.TextSizes"/>.</param>
/// <param name="Label">The name on the page.</param>
/// <param name="Note">Where it is used.</param>
/// <param name="Default">Its size in px when Body is 14 px (<see cref="TextSteps.BaseBody"/>): what it is until changed, and its ratio to Body.</param>
public sealed record TextStep(string Key, string Label, string Note, double Default);

/// <summary>The sizable steps of the type scale and how a size is worked out from Body and the user's rule.</summary>
public static class TextSteps
{
    /// <summary>The body size the defaults are written for.</summary>
    public const double BaseBody = 14;

    /// <summary>The smallest and the largest size a step may have, in px.</summary>
    public const double Min = 8, Max = 72;

    public static readonly string Tiny = "tiny", Small = "small", Subtitle = "subtitle", Title = "title", Page = "page", Display = "display";

    public static IReadOnlyList<TextStep> All { get; } =
    [
        new(Tiny, "Tiny", "Axis ticks, badges", 10),
        new(Small, "Small", "Hints, table cells, legends", 12),
        new(Subtitle, "Subtitle", "Card titles", 16),
        new(Title, "Title", "Section titles", 20),
        new(Page, "Page title", "Top of each page", 24),
        new(Display, "Big numbers", "On cards and charts", 32),
    ];

    public static TextStep? Find(string key) => All.FirstOrDefault(s => s.Key == key);

    /// <summary>The size of a step in px for a Body of <paramref name="body"/> px, from its rule (none: linked, the default ratio to Body), kept within <see cref="Min"/> and <see cref="Max"/>.</summary>
    public static double Resolve(string key, IReadOnlyDictionary<string, TextSizeRule> rules, double body)
    {
        var step = Find(key) ?? throw new ArgumentException($"Unknown text step \"{key}\"", nameof(key));
        var linked = Math.Round(step.Default * body / BaseBody, 1);
        if (!rules.TryGetValue(key, out var rule))
        {
            return linked;
        }

        var px = rule.Mode switch
        {
            FontMode.Adjust => body + rule.Value,
            FontMode.Set => rule.Value,
            _ => linked
        };
        return Math.Clamp(Math.Round(px, 1), Min, Max);
    }
}
