// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Nodes;

namespace AiStackprint.Services;

/// <summary>
/// Renames the font settings of earlier versions to the roles named for where they are used (<c>emphasis</c> is <c>name</c>, <c>heading</c> is <c>cardTitle</c>, and so on),
/// in settings.json and in an import: a saved rule moves to its new key (<c>notes</c> to both <c>description</c> and <c>tableCell</c>), and every <c>parent</c> is rewritten,
/// so a customised font is kept and the whole block is not reset for naming a parent that no longer exists.
/// </summary>
internal static class FontRoleMigration
{
    private static readonly Dictionary<string, string[]> _renamed = new()
    {
        ["emphasis"] = ["name"],
        ["heading"] = ["cardTitle"],
        ["page"] = ["pageTitle"],
        ["numbers"] = ["figure"],
        ["notes"] = ["description", "tableCell"],
        ["fine"] = ["chartLabel", "menuSection"],
        ["menu"] = ["menuItem"],
        ["log"] = ["code"]
    };

    public static void Apply(JsonObject settings)
    {
        if (settings["fonts"] is not JsonObject fonts || !_renamed.Keys.Any(fonts.ContainsKey))
        {
            return;
        }

        var old = new List<(string Key, JsonNode? Rule)>();
        foreach (var key in _renamed.Keys)
        {
            if (fonts.Remove(key, out var rule))
            {
                old.Add((key, rule));
            }
        }

        foreach (var (key, rule) in old)
        {
            foreach (var target in _renamed[key])
            {
                if (!fonts.ContainsKey(target) && rule is JsonObject o)
                {
                    fonts[target] = o.DeepClone();   // a rule saved for an old key applies to every role it split into
                }
            }
        }

        foreach (var (_, rule) in fonts)
        {
            if (rule is JsonObject o && o["parent"] is JsonValue p && p.TryGetValue(out string? parent) && parent != null && _renamed.TryGetValue(parent, out var to))
            {
                o["parent"] = to[0];
            }
        }
    }
}
