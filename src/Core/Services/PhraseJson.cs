// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiStackprint.Services;

/// <summary>
/// A <see cref="Phrase"/> in a cache file: <c>["skill.brokenLink", "link", "ref.md"]</c>, the id, then each value's name and value (a string, a number or another phrase).
/// Anything else, and an id this version does not have, is a <see cref="JsonException"/>: the cache counts as missing.
/// </summary>
internal sealed class PhraseJson : JsonConverter<Phrase>
{
    public override Phrase Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartArray || !reader.Read() || reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("Not a phrase");
        }

        var id = reader.GetString()!;
        var values = new List<(string, object)>();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            var name = reader.TokenType == JsonTokenType.String ? reader.GetString()! : throw new JsonException("Not a phrase");
            reader.Read();
            values.Add((name, reader.TokenType switch
            {
                JsonTokenType.String => reader.GetString()!,
                JsonTokenType.Number when reader.TryGetInt64(out var n) => n,
                JsonTokenType.StartArray => Read(ref reader, typeToConvert, options),
                _ => throw new JsonException("Not a phrase")
            }));
        }

        var known = id switch
        {
            Phrase.RawId => values is [(_, string)],
            Phrase.DateId => values is [(_, string pattern), (_, string at)] && EnglishTexts.All.ContainsKey(pattern) && DateTime.TryParse(at, CultureInfo.InvariantCulture, out _),
            Phrase.ListId or Phrase.SentencesId or Phrase.DotsId or Phrase.ReasonsId or Phrase.LinesId => true,
            _ => EnglishTexts.All.TryGetValue(id, out var text) && (!text.Text.Plural || values.Exists(v => v is (LanguageText.Count, long)))
        };
        return known ? Phrase.FromFile(id, [.. values]) : throw new JsonException("Unknown phrase " + id);
    }

    public override void Write(Utf8JsonWriter writer, Phrase value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        writer.WriteStringValue(value.Id);
        foreach (var (name, v) in value.Values)
        {
            writer.WriteStringValue(name);
            switch (v)
            {
                case Phrase p:
                    Write(writer, p, options);
                    break;
                case long n:
                    writer.WriteNumberValue(n);
                    break;
                default:
                    writer.WriteStringValue(v.ToString());
                    break;
            }
        }

        writer.WriteEndArray();
    }
}
