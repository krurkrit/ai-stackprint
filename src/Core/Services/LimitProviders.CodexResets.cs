// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net.Http.Headers;
using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// Codex's limit resets: GET chatgpt.com/backend-api/wham/rate-limit-reset-credits, the list the Codex app shows. Read only: the call that redeems
/// a reset exists on the same path, and this app never makes it.
/// </summary>
public partial class CodexLimits
{
    public string? AlsoAsks => "the list of your limit resets (their expiry dates)";

    public async Task<IReadOnlyList<LimitReset>?> Resets(HttpClient http, Credential c, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "https://chatgpt.com/backend-api/wham/rate-limit-reset-credits");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", c.Token);
        if (c.Extra?.GetValueOrDefault("account") is { } acc)
        {
            req.Headers.Add("ChatGPT-Account-Id", acc);
        }

        return ParseResets(await LimitProviders.Send(http, req, ct).ConfigureAwait(false), DateTime.Now);
    }

    /// <summary>The resets in "credits" that can still be used: status "available" (or none given), supported by the plan, not yet expired. Soonest first.</summary>
    public static List<LimitReset> ParseResets(string json, DateTime now)
    {
        using var doc = JsonDocument.Parse(json, LimitProviders._lenient);
        var list = new List<LimitReset>();
        if (!doc.RootElement.TryGetProperty("credits", out var credits) || credits.ValueKind != JsonValueKind.Array)
        {
            return list;
        }

        foreach (var e in credits.EnumerateArray())
        {
            var status = e.OptStr("status");
            var supported = !(e.ValueKind == JsonValueKind.Object && e.TryGetProperty("is_supported_by_plan", out var s) && s.ValueKind == JsonValueKind.False);
            if ((status != null && !status.Equals("available", StringComparison.OrdinalIgnoreCase)) || !supported || LimitProviders.Time(e, "expires_at") is not { } expires || expires <= now)
            {
                continue;
            }

            list.Add(new(expires, LimitProviders.Time(e, "granted_at"), e.OptStr("title") ?? "Limit reset"));
        }

        return [.. list.OrderBy(r => r.ExpiresAt)];
    }
}
