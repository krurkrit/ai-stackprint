// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// The outage a provider's public status page reports now. A GET of that page only, with nothing about the user; asked only while
/// <see cref="Models.Settings.CheckStatus"/> is on, at most once in <see cref="Every"/>. A failed or unreadable answer says nothing.
/// </summary>
public static class ProviderStatus
{
    public static readonly TimeSpan Every = TimeSpan.FromMinutes(5);

    /// <summary>The status host of each limit provider that has one.</summary>
    public static readonly IReadOnlyDictionary<string, string> Hosts = new Dictionary<string, string>
    {
        ["claude"] = "status.claude.com",
        ["codex"] = "status.openai.com",
        ["copilot"] = "www.githubstatus.com"
    };

    /// <summary>Tests give it a client that answers from a function.</summary>
    internal static HttpClient Http { get; set; } = new(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(10) };

    private static readonly Dictionary<string, (DateTime At, Task<string?> Outage)> _asked = [];

    /// <summary>"Partial System Outage" and such; null when all is well, the page cannot be read, or the provider has none.</summary>
    public static Task<string?> Outage(string provider)
    {
        if (!Hosts.TryGetValue(provider, out var host))
        {
            return Task.FromResult<string?>(null);
        }

        lock (_asked)
        {
            if (!_asked.TryGetValue(provider, out var last) || DateTime.UtcNow - last.At >= Every)
            {
                _asked[provider] = last = (DateTime.UtcNow, Ask(host));
            }

            return last.Outage;
        }
    }

    private static async Task<string?> Ask(string host)
    {
        try
        {
            return Parse(await Http.GetStringAsync(new Uri($"https://{host}/api/v2/status.json")).ConfigureAwait(false));
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }

    /// <summary>The Statuspage reply: <c>status.indicator</c> "none" is all well.</summary>
    public static string? Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var status = doc.RootElement.Get("status");
        return status.OptStr("indicator") is null or "none" ? null : status.OptStr("description");
    }
}
