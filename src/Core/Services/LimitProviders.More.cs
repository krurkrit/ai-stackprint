// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using Microsoft.Data.Sqlite;

namespace AiStackprint.Services;

/// <summary>
/// Cursor: the session token the IDE keeps in state.vscdb (read-only), GET cursor.com/api/usage-summary as its dashboard does.
/// The reply's shape is not published: only percentages and used/limit pairs found in it are shown.
/// </summary>
public partial class CursorLimits : ILimitProvider
{
    public string Id => "cursor";
    public string Host => "cursor.com";
    public string Sends => "Its saved sign-in and user id";

    /// <summary>Another database file, for tests (null = the one Cursor keeps).</summary>
    internal static string? DbOverride { get; set; }

    private static string Db(string home) =>
        DbOverride ??
        (OperatingSystem.IsWindows() ? Path.Combine(PathUtil.SystemFolder(Environment.SpecialFolder.ApplicationData), "Cursor", "User", "globalStorage", "state.vscdb")
        : OperatingSystem.IsMacOS() ? Path.Combine(home, "Library", "Application Support", "Cursor", "User", "globalStorage", "state.vscdb")
        : Path.Combine(home, ".config", "Cursor", "User", "globalStorage", "state.vscdb"));

    public Credential? Credential(string home)
    {
        var db = Db(home);
        if (!File.Exists(db))
        {
            return null;
        }

        using var con = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = db,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ToString());
        con.Open();
        string? Get(string key)
        {
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT value FROM ItemTable WHERE key = $k LIMIT 1";
            cmd.Parameters.AddWithValue("$k", key);
            return (cmd.ExecuteScalar() as string)?.Trim('"');
        }
        if (Get("cursorAuth/accessToken") is not { Length: > 0 } token)
        {
            return null;
        }

        var sub = LimitProviders.JwtClaims(token)?.OptStr("sub") ?? "";
        var user = sub.Contains('|') ? sub[(sub.LastIndexOf('|') + 1)..] : sub;
        var plan = Get("cursorAuth/stripeMembershipType");
        return new(token, LimitProviders.JwtExpiry(token), db, plan == null ? null : LimitProviders.Cap(plan), new Dictionary<string, string> { ["user"] = user });
    }

    public async Task<LimitSnapshot> Fetch(HttpClient http, Credential c, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "https://cursor.com/api/usage-summary");
        req.Headers.Add("Cookie", $"WorkosCursorSessionToken={c.Extra?.GetValueOrDefault("user")}%3A%3A{c.Token}");
        return Parse(await LimitProviders.Send(http, req, ct).ConfigureAwait(false), DateTime.Now);
    }

    public static LimitSnapshot Parse(string json, DateTime now)
    {
        using var doc = JsonDocument.Parse(json);
        var windows = new List<LimitWindow>();
        DateTime? reset = null;
        string? plan = null;
        void Walk(JsonElement e, string path)
        {
            if (e.ValueKind == JsonValueKind.Array)
            {
                foreach (var v in e.EnumerateArray()) { Walk(v, path); }
                return;
            }
            if (e.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            if (e.OptNum("used") is { } used && e.OptNum("limit") is { } limit && limit > 0)
            {
                windows.Add(new(Name(path), 100 * used / limit, null));
            }

            foreach (var p in e.EnumerateObject())
            {
                var lower = p.Name.ToLowerInvariant();
                if (p.Value.ValueKind == JsonValueKind.Number && lower.Contains("percent") && p.Value.GetDouble() is >= 0 and <= 100)
                {
                    windows.Add(new(Name(path == "" ? p.Name : path), p.Value.GetDouble(), null));
                }
                else if (lower is "billingcycleend" or "cycleend" or "resetat")
                {
                    reset ??= LimitProviders.Time(e, p.Name);
                }
                else if (lower is "membershiptype" or "plan" && p.Value.ValueKind == JsonValueKind.String)
                {
                    plan ??= p.Value.GetString();
                }
                else
                {
                    Walk(p.Value, p.Name);
                }
            }
        }
        Walk(doc.RootElement, "");
        var list = windows.DistinctBy(w => w.Name).Select(w => w with { ResetsAt = reset }).ToList();
        return new(plan == null ? null : LimitProviders.Cap(plan), list, now, list.Count == 0 ? "Cursor's reply had no usage figures this app recognizes." : null);
    }

    private static string Name(string key) => LimitProviders.Cap(WordStart().Replace(key, " $1").ToLowerInvariant());

    [System.Text.RegularExpressions.GeneratedRegex("(?<=[a-z])([A-Z])")]
    private static partial System.Text.RegularExpressions.Regex WordStart();
}
