// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiStackprint.Services;

/// <summary>A phrase in a file that holds more than it (state.json): one that cannot be read (an older version's text, an id that is gone) is none, so the rest of the file still loads.</summary>
internal sealed class KeptPhraseJson : JsonConverter<Phrase?>
{
    public override Phrase? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var value = JsonDocument.ParseValue(ref reader);
        try { return value.Deserialize<Phrase>(); }
        catch (JsonException) { return null; }
    }

    public override void Write(Utf8JsonWriter writer, Phrase? value, JsonSerializerOptions options) => JsonSerializer.Serialize(writer, value);
}
