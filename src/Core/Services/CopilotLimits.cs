// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net.Http.Headers;
using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>GitHub Copilot: the GitHub token the Copilot CLI or editor plugin saved, GET api.github.com/copilot_internal/user (plan and monthly quotas).</summary>
public class CopilotLimits : ILimitProvider
{
    public string Id => "copilot";
    public string Host => "api.github.com";

    public Credential? Credential(string home)
    {
        // Copilot CLI (when it is not using the keychain), then the editor plugins' apps.json
        var cli = Path.Combine(Environment.GetEnvironmentVariable("COPILOT_HOME") is { Length: > 0 } h ? h : Path.Combine(home, ".copilot"), "config.json");
        using (var doc = LimitProviders.ReadJson(cli))
        {
            if (doc?.RootElement.Get("copilotTokens") is { ValueKind: JsonValueKind.Object } tokens)
            {
                foreach (var t in tokens.EnumerateObject())
                {
                    if (Token(t.Value) is { } tok)
                    {
                        return new(tok, null, cli, null);
                    }
                }
            }
        }

        var apps = OperatingSystem.IsWindows() ? Path.Combine(PathUtil.SystemFolder(Environment.SpecialFolder.LocalApplicationData), "github-copilot", "apps.json")
            : Path.Combine(home, ".config", "github-copilot", "apps.json");
        using (var doc = LimitProviders.ReadJson(apps))
        {
            if (doc?.RootElement is { ValueKind: JsonValueKind.Object } root)
            {
                foreach (var a in root.EnumerateObject().Where(a => a.Name.StartsWith("github.com")).OrderBy(a => a.Name, StringComparer.Ordinal))
                {
                    if (a.Value.OptStr("oauth_token") is { Length: > 0 } tok)
                    {
                        return new(tok, null, apps, null);
                    }
                }
            }
        }

        return null;
    }

    private static string? Token(JsonElement v) => v.ValueKind == JsonValueKind.String ? v.GetString() : v.OptStr("token") ?? v.OptStr("value") ?? v.OptStr("oauth_token");

    public async Task<LimitSnapshot> Fetch(HttpClient http, Credential c, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/copilot_internal/user");
        req.Headers.Authorization = new AuthenticationHeaderValue("token", c.Token);
        req.Headers.Accept.ParseAdd("application/json");
        req.Headers.Add("X-GitHub-Api-Version", "2025-04-01");
        return Parse(await LimitProviders.Send(http, req, ct).ConfigureAwait(false), DateTime.Now);
    }

    /// <summary>copilot_plan, and quota_snapshots: used = 100 − percent_remaining (or from entitlement and remaining); unlimited ones are left out.</summary>
    public static LimitSnapshot Parse(string json, DateTime now)
    {
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement;
        var reset = LimitProviders.Time(r, "quota_reset_date_utc") ?? LimitProviders.Time(r, "quota_reset_date");
        var windows = new List<LimitWindow>();
        if (r.Get("quota_snapshots") is { ValueKind: JsonValueKind.Object } q)
        {
            foreach (var s in q.EnumerateObject().OrderBy(s => s.Name == "premium_interactions" ? 0 : 1).ThenBy(s => s.Name))
            {
                if (s.Value.ValueKind != JsonValueKind.Object || s.Value.TryGetProperty("unlimited", out var u) && u.ValueKind == JsonValueKind.True)
                {
                    continue;
                }

                double? used = s.Value.OptNum("percent_remaining") is { } left ? 100 - left
                    : s.Value.OptNum("entitlement") is { } ent && ent > 0 && s.Value.OptNum("remaining") is { } rem ? 100 * (ent - rem) / ent : null;
                if (used != null)
                {
                    windows.Add(new(s.Name == "premium_interactions" ? "Premium requests" : LimitProviders.Cap(s.Name), used.Value, reset));
                }
            }
        }

        var plan = r.OptStr("copilot_plan");
        return new(plan == null ? null : LimitProviders.Cap(plan), windows, now);
    }
}
