// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Providers: where an app sends its requests, from its <see cref="AppDefinition.Routes"/> (a switch such as Bedrock, or a base URL). Of a base URL only
/// the host and port are kept: never the user name, password, path or query. Read-only; nothing is saved. The environment lookup and the home folder
/// are passed in, so a test never reads the real ones.
/// </summary>
public sealed class RouteScan(string home, Func<string, string?> env)
{
    public static readonly Phrase Direct = Phrase.Of("provider.route.direct");

    /// <summary>This computer: Windows user and system variables, then the environment this app started with; the real home folder.</summary>
    public static RouteScan ForThisComputer() => new(PathUtil.Home, name =>
        (OperatingSystem.IsWindows() ? Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User)
            ?? Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Machine) : null)
        ?? Environment.GetEnvironmentVariable(name));

    /// <summary>The app's routes that are set (<c>through Bedrock</c>, <c>through api.example.com</c>, a local host), else <see cref="Direct"/>; null when the app lists none.</summary>
    public ProviderRoute? Of(AppDefinition app)
    {
        if (app.Routes.Count == 0)
        {
            return null;
        }

        foreach (var r in app.Routes)
        {
            foreach (var value in r.Names.Select(n => Value(r, n)).OfType<string>())
            {
                if (r.Url)
                {
                    if (Host(value) is { } host)
                    {
                        return host;
                    }
                }
                else if (On(value) && r.Label is { Length: > 0 } label)
                {
                    return new(Phrase.Of("provider.through", ("name", label)), false);
                }
            }
        }
        return new(Direct, false);
    }

    /// <summary>A base URL as a route: its host (and a port that is not the default), marked local for this computer. Null when it is not a URL.</summary>
    public static ProviderRoute? Host(string value)
    {
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.Host.Length == 0)
        {
            return null;
        }

        var host = uri.IsDefaultPort ? uri.Host : $"{uri.Host}:{uri.Port}";
        if (uri.IsLoopback)
        {
            return new(uri.Port == 11434 ? Phrase.Raw(host + " (Ollama)") : Phrase.Of("provider.route.local", ("host", host)), true);
        }
        return new(Phrase.Of("provider.through", ("name", host)), false);
    }

    private static bool On(string value) => value.Trim().ToLowerInvariant() is { Length: > 0 } v && v is not ("0" or "false" or "no" or "off");

    /// <summary>Each provider's route where a json path has a <c>*</c> (OpenCode: one table per provider): the provider's name and its route.</summary>
    public IReadOnlyList<(string Id, ProviderRoute Route)> PerProvider(AppDefinition app)
    {
        var found = new Dictionary<string, ProviderRoute>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in app.Routes.Where(r => r.Url && r.Names.Any(n => n.Contains('*', StringComparison.Ordinal))))
        {
            foreach (var name in r.Names)
            {
                foreach (var (id, value) in Values(r, name))
                {
                    if (id != null && Host(value) is { } route)
                    {
                        found.TryAdd(id, route);
                    }
                }
            }
        }

        return [.. found.Select(kv => (kv.Key, kv.Value)).OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase)];
    }

    private string? Value(RouteSource r, string name) => Values(r, name).Select(v => v.Value).FirstOrDefault();

    private IEnumerable<(string? Id, string Value)> Values(RouteSource r, string name)
    {
        if (r.Kind == "env")
        {
            return env(name) is { Length: > 0 } v ? [(null, v)] : [];
        }

        if (r.Kind is not ("json" or "toml" or "yaml" or "dotenv") || r.Path is not { Length: > 0 } path)
        {
            return [];
        }

        var file = path == "~" || path.StartsWith("~/") || path.StartsWith("~\\")
            ? Path.Combine(home, path[1..].TrimStart('/', '\\')).Replace('/', Path.DirectorySeparatorChar)
            : Environment.ExpandEnvironmentVariables(path).Replace('/', Path.DirectorySeparatorChar);
        try
        {
            if (!File.Exists(file) || new FileInfo(file).Length > RouteFiles.MaxBytes)
            {
                return [];
            }

            var text = File.ReadAllText(file);
            return r.Kind switch
            {
                "toml" => RouteFiles.Toml(text, name) is { } t ? [(null, t)] : [],
                "yaml" => RouteFiles.Yaml(text, name) is { } y ? [(null, y)] : [],
                "dotenv" => RouteFiles.DotEnv(text, name) is { } d ? [(null, d)] : [],
                _ => Json(text, name)
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return []; }
    }

    private static List<(string? Id, string Value)> Json(string text, string name)
    {
        using var doc = JsonDocument.Parse(text, ConfigJson.Jsonc);
        var found = new List<(string? Id, string Value)>();
        Walk(doc.RootElement, name.Split('.'), 0, null, found);
        return found;
    }

    private static void Walk(JsonElement e, string[] parts, int at, string? id, List<(string? Id, string Value)> found)
    {
        if (at == parts.Length)
        {
            var text = e.ValueKind switch
            {
                JsonValueKind.String => e.GetString(),
                JsonValueKind.True => "true",
                JsonValueKind.Number => e.GetRawText(),
                _ => null
            };
            if (text != null)
            {
                found.Add((id, text));
            }

            return;
        }

        if (e.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        if (parts[at] == "*")
        {
            foreach (var p in e.EnumerateObject())
            {
                Walk(p.Value, parts, at + 1, p.Name, found);
            }
        }
        else if (e.TryGetProperty(parts[at], out var next))
        {
            Walk(next, parts, at + 1, id, found);
        }
    }
}
