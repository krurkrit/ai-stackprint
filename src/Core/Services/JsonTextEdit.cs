// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;
using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// Small edits to the text of a JSON file that keep everything else as written: comments, order, spacing and line endings (writing a parsed tree back would lose them).
/// Positions come from <see cref="Utf8JsonReader"/>, so they are counted in UTF-8 bytes and the edit is made on the bytes.
/// </summary>
public static class JsonTextEdit
{
    private static readonly JsonReaderOptions _jsonc = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>
    /// Sets <paramref name="key"/> of the root object to <paramref name="value"/> (JSON text, such as <c>90</c>). Where the key is, only its value changes (the last one, when the key is
    /// there twice, as parsers keep the last); else the key is added as the first member, with the first member's indent and the file's line ending.
    /// Throws <see cref="JsonException"/> when the text is not JSON and <see cref="InvalidOperationException"/> when its root is not an object.
    /// </summary>
    public static string SetTopLevel(string json, string key, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(json);
        var reader = new Utf8JsonReader(bytes, _jsonc);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
        {
            throw new InvalidOperationException("The file's root is not a JSON object.");
        }

        var open = (int)reader.TokenStartIndex;
        int? first = null;
        (int Start, int End)? found = null;
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)   // each value is skipped whole, so the reader only stops on the root's names and its closing }
        {
            first ??= (int)reader.TokenStartIndex;
            var match = reader.ValueTextEquals(key);
            reader.Read();
            var start = (int)reader.TokenStartIndex;
            reader.Skip();
            if (match)
            {
                found = (start, (int)reader.BytesConsumed);
            }
        }

        if (reader.TokenType != JsonTokenType.EndObject)
        {
            throw new InvalidOperationException("The file's root object does not end.");
        }

        if (found is { } v)
        {
            return Splice(bytes, v.Start, v.End, value);
        }

        var nl = json.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var member = JsonSerializer.Serialize(key) + ": " + value;
        if (first is not { } f)
        {
            var close = (int)reader.TokenStartIndex;
            return bytes.AsSpan(open + 1, close - open - 1).Trim(" \t\r\n"u8).IsEmpty
                ? Splice(bytes, open + 1, close, nl + "  " + member + nl)   // {} or { }: the key on a line of its own
                : Splice(bytes, open + 1, open + 1, nl + "  " + member);     // only comments inside: they stay after the key
        }

        var lineStart = Array.LastIndexOf(bytes, (byte)'\n', f - 1, f - open) + 1;
        if (lineStart == 0)
        {
            return Splice(bytes, f, f, member + ", ");   // { "a": 1 } on one line: the key goes before the first member, on the same line
        }

        var indent = bytes.AsSpan(lineStart, f - lineStart);
        var copy = indent.Trim(" \t"u8).IsEmpty ? Encoding.UTF8.GetString(indent) : "  ";   // a comment before the first member on its line: two spaces
        return Splice(bytes, open + 1, open + 1, nl + copy + member + ",");
    }

    private static string Splice(byte[] bytes, int from, int to, string insert) =>
        Encoding.UTF8.GetString(bytes, 0, from) + insert + Encoding.UTF8.GetString(bytes, to, bytes.Length - to);
}
