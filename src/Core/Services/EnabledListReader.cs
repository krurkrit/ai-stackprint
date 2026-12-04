// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>Plugins an app lists as enabled in a settings file: "enabledPlugins": { "name@marketplace": true } (Factory Droid).</summary>
internal sealed class EnabledListReader : IPluginReader
{
    public string Format => "enabled-list";

    public void Read(string path, PluginContext ctx, List<Item> rows)
    {
        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            });
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("enabledPlugins", out var list) || list.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            foreach (var p in list.EnumerateObject())
            {
                rows.Add(new Item("Plugin", p.Name, "", ctx.App.Name, ctx.Level, path)
                {
                    App = ctx.App.Id,
                    Project = ctx.Project,
                    LevelLabel = ctx.Source?.Label,
                    Scope = p.Value.ValueKind == JsonValueKind.False ? "disabled" : null
                });
            }
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { }
    }
}
