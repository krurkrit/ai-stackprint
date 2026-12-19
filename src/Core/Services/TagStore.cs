// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;
using System.Text.Json.Nodes;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>Saves your tags (<c>~/.ai-stackprint/tags.json</c>). Only AI Stackprint reads it; no app's own file is touched.</summary>
public static class TagStore
{
    internal const string FileName = "tags.json";
    private static readonly VersionedJson _format = new("tags", 1);

    public static string File => Path.Combine(DataFolder.Root, FileName);

    public static TagSet Load(string? file = null)
    {
        file ??= File;
        try
        {
            var set = _format.Read(file, Path.Combine(Path.GetDirectoryName(Path.GetFullPath(file))!, "backups"))?.Deserialize<TagSet>(AppCatalog._opt) ?? new();
            set.Items = new(set.Items.Where(kv => kv.Value.Count > 0), StringComparer.Ordinal);
            return set;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    public static void Save(TagSet set, string? file = null)
    {
        try
        {
            _format.Write(file ?? File, (JsonObject)JsonSerializer.SerializeToNode(set, AppCatalog._opt)!);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // kept for this run only
        }
    }
}
