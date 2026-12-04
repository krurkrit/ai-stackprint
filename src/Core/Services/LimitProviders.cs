// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// Providers for live limits. Every endpoint here is the one the app's own client calls and is undocumented: replies are read leniently,
/// and anything not recognized is left out rather than guessed.
/// </summary>
public static class LimitProviders
{
    public static readonly ILimitProvider[] All = [new ClaudeLimits(), new CodexLimits(), new CopilotLimits(), new CursorLimits(), new GeminiLimits()];
    public static ILimitProvider? Find(string? id) => id == null ? null : All.FirstOrDefault(p => p.Id == id);

    internal static readonly JsonDocumentOptions _lenient = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };

    internal static JsonDocument? ReadJson(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return JsonDocument.Parse(fs, _lenient);
    }

    // Null when missing (LogParsers' Str/Num return "" and 0), so absent fields are told apart from zero
    internal static string? OptStr(this JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    internal static double? OptNum(this JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;

    /// <summary>The claims of a JWT (not verified: only read for its expiry and plan).</summary>
    public static JsonElement? JwtClaims(string token)
    {
        var parts = token.Split('.');
        if (parts.Length < 2)
        {
            return null;
        }

        try
        {
            var s = parts[1].Replace('-', '+').Replace('_', '/');
            s = s.PadRight(s.Length + (4 - s.Length % 4) % 4, '=');
            using var doc = JsonDocument.Parse(Convert.FromBase64String(s));
            return doc.RootElement.Clone();
        }
        catch (Exception e) when (e is FormatException or JsonException) { return null; }
    }

    public static DateTime? JwtExpiry(string token) => JwtClaims(token)?.OptNum("exp") is { } exp ? DateTimeOffset.FromUnixTimeSeconds((long)exp).UtcDateTime : null;

    internal static async Task<string> Send(HttpClient http, HttpRequestMessage req, CancellationToken ct)
    {
        req.Headers.UserAgent.ParseAdd("AiStackprint/1.0");
        using var res = await http.SendAsync(req, ct).ConfigureAwait(false);
        if (!res.IsSuccessStatusCode)
        {
            throw new LimitHttpException(res.StatusCode, res.Headers.RetryAfter?.Delta ?? (res.Headers.RetryAfter?.Date is { } d ? d - DateTimeOffset.UtcNow : null));
        }

        return await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
    }

    internal static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..].Replace('_', ' ');

    internal static DateTime? Time(JsonElement e, string name) =>
        e.OptStr(name) is { } s && DateTimeOffset.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var t) ? t.LocalDateTime
        : e.OptNum(name) is { } n && n > 1e9 ? DateTimeOffset.FromUnixTimeSeconds((long)(n > 1e12 ? n / 1000 : n)).LocalDateTime : null;
}
