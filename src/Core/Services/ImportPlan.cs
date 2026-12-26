// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Nodes;

namespace AiStackprint.Services;

/// <summary>What an import would do, shown before anything is written.</summary>
/// <param name="AllValues">The file holds every value, not only the exporter's changes (explained in the preview).</param>
/// <param name="MissingProjects">Project folders in the file that do not exist here: locate each or skip it.</param>
/// <param name="Notes">What is left out and why (network consents, apps that are built in now).</param>
/// <summary>What an import would change (<see cref="DataImport.Plan(string, DataFiles)"/>), shown before <see cref="DataImport.Apply(ImportPlan, DataFiles, IReadOnlyDictionary{string, string}, DateTime)"/>.</summary>
public sealed record ImportPlan(JsonObject Data, bool AllValues, List<ImportChange> Changes, List<string> MissingProjects, List<Phrase> Notes)
{
    /// <summary>The name of the file it came from, for the record History shows ("ai-stackprint-export.json").</summary>
    public string? From { get; init; }
}
