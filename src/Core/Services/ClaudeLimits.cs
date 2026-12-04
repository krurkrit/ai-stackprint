// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net.Http.Headers;
using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>Claude Code: ~/.claude/.credentials.json (claudeAiOauth) or CLAUDE_CODE_OAUTH_TOKEN, GET api.anthropic.com/api/oauth/usage — the reply /usage shows.</summary>
public partial class ClaudeLimits : ILimitProvider
{
    public string Id => "claude";
    public string Host => "api.anthropic.com";
    public IReadOnlyList<string>? SignIn => ["claude", "auth", "login"];

    public Credential? Credential(string home) => Find(home, Environment.GetEnvironmentVariable);

    /// <summary>The sign-in file first; without one, the token in CLAUDE_CODE_OAUTH_TOKEN (read from <paramref name="env"/>), kept in memory like the file's.</summary>
    public static Credential? Find(string home, Func<string, string?> env)
    {
        var dir = env("CLAUDE_CONFIG_DIR") is { Length: > 0 } c ? c : Path.Combine(home, ".claude");
        var file = Path.Combine(dir, ".credentials.json");
        using var doc = LimitProviders.ReadJson(file);
        var o = doc?.RootElement.Get("claudeAiOauth") ?? default;
        if (o.OptStr("accessToken") is not { Length: > 0 } token)
        {
            return env("CLAUDE_CODE_OAUTH_TOKEN") is { Length: > 0 } fromEnv ? new(fromEnv.Trim(), null, file, null) : null;
        }

        DateTime? exp = o.OptNum("expiresAt") is { } ms ? DateTimeOffset.FromUnixTimeMilliseconds((long)ms).UtcDateTime : null;
        return new(token, exp, file, Plan(o.OptStr("subscriptionType"), o.OptStr("rateLimitTier")));
    }

    /// <summary>"max" + "default_claude_max_20x" → "Max 20x".</summary>
    public static string? Plan(string? type, string? tier)
    {
        if (string.IsNullOrEmpty(type))
        {
            return null;
        }

        var mult = tier is { } t && TierMultiplier().Match(t) is { Success: true } m ? " " + m.Groups[1].Value : "";
        return LimitProviders.Cap(type) + mult;
    }

    public async Task<LimitSnapshot> Fetch(HttpClient http, Credential c, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.anthropic.com/api/oauth/usage");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", c.Token);
        req.Headers.Add("anthropic-beta", "oauth-2025-04-20");
        return Parse(await LimitProviders.Send(http, req, ct).ConfigureAwait(false), DateTime.Now);
    }

    /// <summary>Every object with a numeric "utilization" is a window (five_hour, seven_day, per-model ones); null windows are left out.</summary>
    public static LimitSnapshot Parse(string json, DateTime now)
    {
        using var doc = JsonDocument.Parse(json);
        var windows = new List<LimitWindow>();
        string? note = null;
        foreach (var p in doc.RootElement.EnumerateObject())
        {
            if (p.Name == "extra_usage" && p.Value.ValueKind == JsonValueKind.Object && p.Value.TryGetProperty("is_enabled", out var on) && on.ValueKind == JsonValueKind.True)
            {
                note = "Extra usage is on.";
            }

            if (p.Value.OptNum("utilization") is not { } u)
            {
                continue;
            }

            var name = p.Name switch { "five_hour" => "5-hour", "seven_day" => "Weekly", "extra_usage" => "Extra usage", _ when p.Name.StartsWith("seven_day_") => "Weekly · " + LimitProviders.Cap(p.Name[10..]), _ => LimitProviders.Cap(p.Name) };
            windows.Add(new(name, u, LimitProviders.Time(p.Value, "resets_at")));
        }
        return new(null, windows, now, note);
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"(\d+x)\b")]
    private static partial System.Text.RegularExpressions.Regex TierMultiplier();
}
