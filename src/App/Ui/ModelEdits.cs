// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>Reads and saves your model changes; tests use a temp file instead of ~/.ai-stackprint/models.json.</summary>
internal sealed record ModelEdits(Func<List<ModelRow>> Rows, Func<string, IReadOnlyDictionary<string, string?>, string?> Save, Func<string, string?, string?> Reset)
{
    public static ModelEdits Mine { get; } = new(ModelCatalog.Rows, ModelCatalog.Save, ModelCatalog.Reset);
}
