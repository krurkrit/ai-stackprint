// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>Reads and saves your model changes; tests use a temp file instead of ~/.ai-stackprint/models.json.</summary>
internal sealed record ModelEdits(Func<List<ModelRow>> Rows, Func<string, IReadOnlyDictionary<string, string?>, Phrase?> Save, Func<string, string?, Phrase?> Reset)
{
    public static ModelEdits Mine { get; } = new(ModelCatalog.Rows, ModelCatalog.Save, ModelCatalog.Reset);
}
