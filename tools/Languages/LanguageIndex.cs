// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

using AiStackprint.Services;

namespace AiStackprint.Languages;

/// <summary><c>languages/index.json</c>: what the app shows before a language is downloaded, and how it knows it got the right file.</summary>
internal static class LanguageIndex
{
    public const int Version = 1;

    private static readonly JsonSerializerOptions _write = new() { WriteIndented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The list by English name, and the files left out because the app could not read them. Texts that no longer fit the English are only not counted.</summary>
    public static (string Json, IReadOnlyList<(string Path, string Why)> LeftOut) Build(IEnumerable<PublishedFile> files)
    {
        var (all, left) = (new List<(LanguageFile File, PublishedFile From)>(), new List<(string, string)>());
        foreach (var f in files)
        {
            var (file, why) = LanguageReader.Read(f.Path, f.Bytes);
            if (file == null)
            {
                left.Add((f.Path, why!));
            }
            else
            {
                all.Add((file, f));
            }
        }

        var list = all.OrderBy(l => l.File.EnglishName, StringComparer.Ordinal).ThenBy(l => l.From.Path, StringComparer.Ordinal).Select(l => (JsonNode)new JsonObject
        {
            ["file"] = l.From.Path[LanguagePath.Folder.Length..],
            ["locale"] = l.File.Locale,
            ["name"] = l.File.Name,
            ["englishName"] = l.File.EnglishName,
            ["authors"] = new JsonArray([.. l.File.Authors.Select(a => (JsonNode)a)]),
            ["texts"] = l.File.Strings.Count - LanguageChecks.Run(l.File, EnglishTexts.All).Count,
            ["size"] = l.From.Bytes.Length,
            ["date"] = l.From.Date,
            ["commit"] = l.From.Commit,
            ["sha256"] = Convert.ToHexStringLower(SHA256.HashData(l.From.Bytes))
        });
        return (new JsonObject { ["version"] = Version, ["languages"] = new JsonArray([.. list]) }.ToJsonString(_write) + "\n", left);
    }
}
