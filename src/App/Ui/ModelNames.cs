// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>The fields of a model (<see cref="ModelCatalog.Fields"/>) and the axes of the radar charts as shown.</summary>
internal static class ModelNames
{
    /// <summary>A provider as shown: its own name, or Local and Added by you in the language on screen.</summary>
    public static string Provider(string id) => T.Get(Providers.Name(id));

    public static string Field(string field) => T.Get(ModelCatalog.Label(field));

    /// <summary>An axis of a radar chart, where further out is better: a price reads "Cheap input".</summary>
    public static string Axis(string field) => field switch
    {
        "contextWindow" => T.Get("models.context"),
        "maxOutput" => T.Get("models.maxOutput"),
        "price.input" => T.Get("models.axis.input"),
        "price.output" => T.Get("models.axis.output"),
        "price.cacheRead" => T.Get("models.axis.cacheRead"),
        "price.cacheWrite" => T.Get("models.axis.cacheWrite"),
        "intelligence" => T.Get("models.axis.intelligence"),
        "engineering" => T.Get("models.axis.engineering"),
        "finance" => T.Get("models.axis.finance"),
        "legal" => T.Get("models.axis.legal"),
        "strategy" => T.Get("models.axis.strategy"),
        "speed" => T.Get("models.axis.speed"),
        "firstToken" => T.Get("models.axis.firstToken"),
        "costPerTask" => T.Get("models.axis.costPerTask"),
        _ => field
    };
}
