// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;
using System.Text.Json;

namespace AiStackprint.Services;

public static partial class JsonTextEdit
{
    /// <summary>The text after a removal, and the lines of the old text it touched (0-based, both included).</summary>
    public sealed record Removal(string Text, int From, int To);

    /// <summary>
    /// Takes one member or array element out, with its comma; comments, and everything else, stay as written. <paramref name="path"/> is its place: the position of the member or
    /// element in each object or array from the root on (positions, not names: a name can be there twice).
    /// </summary>
    public static Removal Remove(string json, IReadOnlyList<int> path)
    {
        var bytes = Encoding.UTF8.GetBytes(json);
        var (start, end, before) = Place(bytes, path);
        int from = start, to = end;
        int? otherComma = null;
        if (Comma(bytes, end, bytes.Length) is { } after)
        {
            to = after + 1;
        }
        else if (before >= 0)
        {
            otherComma = Comma(bytes, before, start);   // the last one goes: so does the comma before it
        }

        int lineStart = from, lineEnd = to;
        while (lineStart > 0 && IsSpace(bytes[lineStart - 1]) && lineStart - 1 != otherComma)
        {
            lineStart--;
        }

        while (lineEnd < bytes.Length && IsSpace(bytes[lineEnd]))
        {
            lineEnd++;
        }

        if ((lineStart == 0 || bytes[lineStart - 1] == '\n') && lineEnd < bytes.Length && bytes[lineEnd] is (byte)'\r' or (byte)'\n')
        {
            (from, to) = (lineStart, Array.IndexOf(bytes, (byte)'\n', lineEnd) + 1);   // whole lines
        }
        else if (to > end)
        {
            to = lineEnd;
        }
        else
        {
            from = lineStart;
        }

        var head = Encoding.UTF8.GetString(bytes, 0, otherComma ?? from) + (otherComma is { } c ? Encoding.UTF8.GetString(bytes, c + 1, from - c - 1) : "");
        return new(head + Encoding.UTF8.GetString(bytes, to, bytes.Length - to), Line(bytes, otherComma ?? from), Line(bytes, to - 1));
    }

    /// <summary>Where the member (from its name) or element starts and ends, and where the one before it ends (-1: it is the first).</summary>
    private static (int Start, int End, int Before) Place(byte[] bytes, IReadOnlyList<int> path)
    {
        var reader = new Utf8JsonReader(bytes, _jsonc);
        reader.Read();
        int start = 0, before = -1;
        foreach (var n in path)
        {
            before = -1;
            start = Next(ref reader);
            for (var i = 0; i < n; i++)
            {
                reader.Skip();
                before = (int)reader.BytesConsumed;
                start = Next(ref reader);
            }
        }

        reader.Skip();
        return (start, (int)reader.BytesConsumed, before);
    }

    /// <summary>Goes to the next element, or the next member's value; returns where it starts (a member: its name).</summary>
    private static int Next(ref Utf8JsonReader reader)
    {
        reader.Read();
        if (reader.TokenType is JsonTokenType.EndObject or JsonTokenType.EndArray)
        {
            throw new InvalidOperationException("No such place in the file");
        }

        var start = (int)reader.TokenStartIndex;
        if (reader.TokenType == JsonTokenType.PropertyName)
        {
            reader.Read();
        }

        return start;
    }

    /// <summary>The comma between two values, past spaces and comments; null when something else comes first.</summary>
    private static int? Comma(byte[] bytes, int from, int to)
    {
        var i = from;
        while (i < to)
        {
            if (IsSpace(bytes[i]) || bytes[i] is (byte)'\r' or (byte)'\n')
            {
                i++;
            }
            else if (bytes[i] == '/' && i + 1 < to)
            {
                var line = bytes[i + 1] == '/';
                var close = bytes.AsSpan(i + 2, to - i - 2).IndexOf(line ? "\n"u8 : "*/"u8);
                if (close < 0)
                {
                    return null;
                }

                i += 2 + close + (line ? 1 : 2);
            }
            else
            {
                return bytes[i] == ',' ? i : null;
            }
        }

        return null;
    }

    private static bool IsSpace(byte b) => b is (byte)' ' or (byte)'\t';

    private static int Line(byte[] bytes, int at) => bytes.AsSpan(0, at).Count((byte)'\n');
}
