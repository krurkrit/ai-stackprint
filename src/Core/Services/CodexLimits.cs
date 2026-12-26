// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net.Http.Headers;
using System.Text.Json;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>Codex: the rate_limits it writes in its session logs (no network); with live limits on, also GET chatgpt.com/backend-api/wham/usage with ~/.codex/auth.json (and its limit reset list: <see cref="Resets"/>).</summary>
public partial class CodexLimits : ILimitProvider
{
    public string Id => "codex";
    public string Host => "chatgpt.com";
    public Phrase Sends => Phrase.Of("network.sends.account");
    public IReadOnlyList<string>? SignIn => ["codex", "login"];

    public string? FolderVariable => "CODEX_HOME";
    public string OwnFolder(string home) => Environment.GetEnvironmentVariable(FolderVariable!) is { Length: > 0 } c ? c : Path.Combine(home, ".codex");
    public Credential? Credential(string home) => CredentialIn(OwnFolder(home));

    public Credential? CredentialIn(string folder)
    {
        var file = Path.Combine(folder, "auth.json");
        using var doc = LimitProviders.ReadJson(file);
        var t = doc?.RootElement.Get("tokens") ?? default;
        if (t.OptStr("access_token") is not { Length: > 0 } token)
        {
            return null;   // API-key sign-in: no plan limits
        }

        var claims = t.OptStr("id_token") is { } id ? LimitProviders.JwtClaims(id) : null;
        var plan = claims?.Get("https://api.openai.com/auth").OptStr("chatgpt_plan_type");
        var extra = t.OptStr("account_id") is { } acc ? new Dictionary<string, string> { ["account"] = acc } : null;
        return new(token, LimitProviders.JwtExpiry(token), file, plan == null ? null : LimitProviders.Cap(plan), extra) { Account = claims?.OptStr("email") };
    }

    public LimitSnapshot? FromLogs(AppDefinition d, IReadOnlyList<string> projects)
    {
        var files = LogReader.Find(d, projects).Where(f => LogParsers.Find(f.Format) != null).Take(3).ToList();
        var samples = files.SelectMany(f => LogParsers.Find(f.Format)!.Limits(LogReader.Utf8Lines(f.Path, 2 << 20))).ToList();
        if (samples.Count == 0)
        {
            return null;
        }

        var latest = samples.GroupBy(s => s.Name).Select(g => g.MaxBy(s => s.Time)!).OrderBy(s => s.WindowMinutes).ToList();
        return new(null, [.. latest.Select(s => new LimitWindow(s.Name, s.ResetsAt < DateTime.Now ? 0 : s.UsedPercent, s.ResetsAt))], latest.Max(s => s.Time), null, true);
    }

    /// <summary>Every rate_limits reading in the sessions of the last <see cref="LimitHistory.Keep"/> days, one reading per time it was written.</summary>
    public IReadOnlyList<LimitReading> HistoryFromLogs(AppDefinition d, IReadOnlyList<string> projects)
    {
        var since = DateTime.Now - LimitHistory.Keep;
        var files = LogReader.Find(d, projects).Where(f => LogParsers.Find(f.Format) != null && File.GetLastWriteTime(f.Path) >= since).Take(200);
        return [.. files.SelectMany(f => LogParsers.Find(f.Format)!.Limits(LogReader.Utf8Lines(f.Path, 2 << 20))).Where(s => s.Time >= since)
            .GroupBy(s => s.Time).Select(g => new LimitReading(g.Key, [.. g.DistinctBy(s => s.Name).OrderBy(s => s.WindowMinutes).Select(s => new LimitWindow(s.Name, s.UsedPercent, s.ResetsAt))])).OrderBy(r => r.At)];
    }

    public async Task<LimitSnapshot> Fetch(HttpClient http, Credential c, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "https://chatgpt.com/backend-api/wham/usage");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", c.Token);
        if (c.Extra?.GetValueOrDefault("account") is { } acc)
        {
            req.Headers.Add("ChatGPT-Account-Id", acc);
        }

        return Parse(await LimitProviders.Send(http, req, ct).ConfigureAwait(false), DateTime.Now);
    }

    /// <summary>Any object with "used_percent" is a window; its length (seconds or minutes) names it.</summary>
    public static LimitSnapshot Parse(string json, DateTime now)
    {
        using var doc = JsonDocument.Parse(json);
        var windows = new List<LimitWindow>();
        void Walk(JsonElement e)
        {
            if (e.ValueKind == JsonValueKind.Object)
            {
                if (e.OptNum("used_percent") is { } pct)
                {
                    var minutes = e.OptNum("limit_window_seconds") is { } s ? s / 60 : e.OptNum("window_minutes") ?? 0;
                    var reset = LimitProviders.Time(e, "reset_at") ?? LimitProviders.Time(e, "resets_at") ?? (e.OptNum("reset_after_seconds") is { } after ? now.AddSeconds(after) : null);
                    windows.Add(new(minutes switch { 300 => "5-hour", 10080 => "Weekly", > 0 => $"{minutes:0}-minute", _ => "Limit" }, pct, reset));
                }
                foreach (var p in e.EnumerateObject())
                {
                    Walk(p.Value);
                }
            }
            else if (e.ValueKind == JsonValueKind.Array)
            {
                foreach (var v in e.EnumerateArray())
                {
                    Walk(v);
                }
            }
        }
        Walk(doc.RootElement);
        var plan = doc.RootElement.OptStr("plan_type");
        return new(plan == null ? null : LimitProviders.Cap(plan), windows, now);
    }
}
