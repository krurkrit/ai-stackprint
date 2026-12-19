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
    public const string Direct = "direct";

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
                    return new("through " + label, false);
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
            return new(host + (uri.Port == 11434 ? " (Ollama)" : " (local)"), true);
        }
        return new("through " + host, false);
    }

    private static bool On(string value) => value.Trim().ToLowerInvariant() is { Length: > 0 } v && v is not ("0" or "false" or "no" or "off");

    private string? Value(RouteSource r, string name)
    {
        if (r.Kind == "env")
        {
            return env(name) is { Length: > 0 } v ? v : null;
        }

        if (r.Kind != "json" || r.Path is not { Length: > 0 } path)
        {
            return null;
        }

        var file = path == "~" || path.StartsWith("~/") || path.StartsWith("~\\")
            ? Path.Combine(home, path[1..].TrimStart('/', '\\')).Replace('/', Path.DirectorySeparatorChar)
            : path;
        try
        {
            if (!File.Exists(file))
            {
                return null;
            }

            using var doc = JsonDocument.Parse(File.ReadAllText(file), ConfigJson.Jsonc);
            var e = doc.RootElement;
            foreach (var part in name.Split('.'))
            {
                if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(part, out e))
                {
                    return null;
                }
            }
            return e.ValueKind switch
            {
                JsonValueKind.String => e.GetString(),
                JsonValueKind.True => "true",
                JsonValueKind.Number => e.GetRawText(),
                _ => null
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }
}
