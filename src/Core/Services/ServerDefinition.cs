// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using static AiStackprint.Services.ConfigJson;

namespace AiStackprint.Services;

/// <summary>
/// How to start or reach one MCP server, read from its file again for a test (<see cref="McpServer"/> keeps only a masked text). It holds the real values
/// of keys: it lives as long as the test, and nothing of it is saved, logged or shown but names.
/// </summary>
/// <param name="Command">The program and its arguments; empty for a server at an address.</param>
/// <param name="Folder">Where the program starts: the project's folder for a project's server.</param>
public sealed record ServerDefinition(IReadOnlyList<string> Command, Uri? Address, string Folder)
{
    private const int ShortestSecret = 6;   // hiding shorter values would hide ordinary words of the output

    public IReadOnlyDictionary<string, string> Environment { get; private init; } = new Dictionary<string, string>();
    public IReadOnlyDictionary<string, string> Headers { get; private init; } = new Dictionary<string, string>();

    /// <summary>The older way to talk to an address: one stream for the answers, another address for the questions.</summary>
    public bool Stream { get; private init; }

    /// <summary>It runs a package without a fixed version.</summary>
    public bool NotPinned => Command.Count > 0 && McpServers.Unpinned(Command) != null;

    private IReadOnlyList<string> Secrets { get; init; } = [];

    /// <summary>No values: they could end up in a log.</summary>
    public override string ToString() => nameof(ServerDefinition);

    /// <summary>The text without any value of the definition (of six characters or more), and without what looks like a key.</summary>
    public string Hide(string text)
    {
        foreach (var s in Secrets)
        {
            text = text.Replace(s, Hidden, StringComparison.Ordinal);
        }

        return Mask(text);
    }

    /// <param name="plugin">The folder of the plugin that adds the server.</param>
    /// <exception cref="SaidException">It cannot be tested: the file changed, or a variable it needs is not set.</exception>
    public static ServerDefinition Read(McpServer server, string? plugin)
    {
        using var doc = Parse(server.File);
        var found = doc == null ? null : Find(doc.RootElement, server.Fingerprint);
        return found is { } v ? Of(v, server.Project, plugin) : throw new SaidException(Phrase.Of("serverTest.changed"));
    }

    private static JsonDocument? Parse(string file)
    {
        var text = ContextBudget.ReadText(file);
        try
        {
            return JsonDocument.Parse(Path.GetExtension(file).Equals(".toml", StringComparison.OrdinalIgnoreCase) ? McpServers.Toml(text) : text, Jsonc);
        }
        catch (JsonException) { return null; }
    }

    /// <summary>The definition by its fingerprint, wherever in the file it is: what is started is what the scan showed.</summary>
    private static JsonElement? Find(JsonElement e, string fingerprint)
    {
        if (e.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var p in e.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.Object))
        {
            if (Fingerprint.Text(p.Value.GetRawText()) == fingerprint)
            {
                return p.Value;
            }

            if (Find(p.Value, fingerprint) is { } inner)
            {
                return inner;
            }
        }

        return null;
    }

    private static ServerDefinition Of(JsonElement v, string? project, string? plugin)
    {
        var values = new ServerVariables(project, plugin);
        v.TryGetProperty("command", out var c);
        var command = McpServers.CommandOf(v).ConvertAll(values.Fill);
        var environment = new Dictionary<string, string>(StringComparer.Ordinal);
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        void Add(Dictionary<string, string> to, JsonElement of, string key)
        {
            if (of.ValueKind == JsonValueKind.Object && of.TryGetProperty(key, out var map) && map.ValueKind == JsonValueKind.Object)
            {
                foreach (var p in map.EnumerateObject().Where(p => p.Value.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False))
                {
                    to[p.Name] = values.Fill(p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString()! : p.Value.GetRawText());
                }
            }
        }

        foreach (var part in new[] { v, c })
        {
            Add(environment, part, "env");
            Add(environment, part, "environment");
        }

        Add(headers, v, "headers");
        Add(headers, v, "http_headers");   // Codex, and the next two
        if (v.TryGetProperty("env_http_headers", out var named) && named.ValueKind == JsonValueKind.Object)
        {
            foreach (var p in named.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.String))
            {
                headers[p.Name] = values.Of(p.Value.GetString()!);
            }
        }

        if (Str(v, "bearer_token_env_var") is { } token)
        {
            headers["Authorization"] = "Bearer " + values.Of(token);
        }

        var url = command.Count == 0 && McpServers.AddressOf(v) is { } written ? values.Fill(written) : null;
        var cwd = Str(v, "cwd") is { } from ? values.Fill(from) : null;
        if (values.Missing.Count > 0)
        {
            throw new SaidException(Phrase.Of("serverTest.notSet", ("names", Phrase.List(values.Missing))));
        }

        var address = url == null ? null : Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" ? u : throw new SaidException(Phrase.Of("serverTest.badAddress"));
        var all = environment.Values.Concat(headers.Values).ToList();
        return new(command, address, Path.GetFullPath(cwd ?? ".", project ?? PathUtil.Home))
        {
            Environment = environment,
            Headers = headers,
            Stream = Str(v, "type") == "sse" || Str(v, "transport") == "sse",
            Secrets = [.. all.Concat(all.Where(h => h.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)).Select(h => h[7..].Trim())).Concat(values.Used)
                .Concat(SecretsIn(command)).Concat(all.Append(url ?? "").SelectMany(SecretsIn))
                .Where(s => s.Length >= ShortestSecret).Distinct().OrderByDescending(s => s.Length)]
        };
    }
}
