// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Reflection;
using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>The credits list: the built-in default/credits.json, sorted A to Z by name.</summary>
public static class Credits
{
    private static readonly JsonSerializerOptions _opt = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private sealed record Doc(List<Credit> Credits);

    public static List<Credit> All()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("default/credits.json")!;
        var doc = JsonSerializer.Deserialize<Doc>(s, _opt)!;
        return [.. doc.Credits.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)];
    }
}
