// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace AiStackprint.Services;

/// <summary>A JSON-RPC message of a server being tested.</summary>
internal static class ServerMessage
{
    /// <summary>Null for a line that is no message.</summary>
    public static JsonElement? Read(string text)
    {
        if (!text.TrimStart('\uFEFF', ' ').StartsWith('{'))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(text.TrimStart('\uFEFF'));
            return doc.RootElement.TryGetProperty("jsonrpc", out _) ? doc.RootElement.Clone() : null;
        }
        catch (JsonException) { return null; }
    }

    public static bool IsAnswer(JsonElement m, int id) =>
        !m.TryGetProperty("method", out _) && m.TryGetProperty("id", out var i) && (i.ValueKind == JsonValueKind.Number ? i.TryGetInt32(out var n) && n == id : i.ValueKind == JsonValueKind.Null && m.TryGetProperty("error", out _));

    /// <summary>What to answer when the server asks something: that we are here, and no to all else. Null when it only tells something.</summary>
    public static string? Reply(JsonElement m)
    {
        if (!m.TryGetProperty("method", out var method) || !m.TryGetProperty("id", out var id))
        {
            return null;
        }

        var reply = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = JsonNode.Parse(id.GetRawText()) };
        if (method.ValueEquals("ping"))
        {
            reply["result"] = new JsonObject();
        }
        else
        {
            reply["error"] = new JsonObject { ["code"] = -32601, ["message"] = "Method not found" };
        }

        return reply.ToJsonString();
    }
}
