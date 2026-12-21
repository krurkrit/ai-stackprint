// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

namespace AiStackprint.Services;

/// <summary>
/// Reading one value from a <c>.env</c>, YAML (top-level keys) or TOML text for <see cref="RouteScan"/>. Line based, nothing is run and nothing is kept:
/// the caller keeps only the host of a URL. A name that is not there, or a text that does not look right, gives null.
/// </summary>
internal static partial class RouteFiles
{
    /// <summary>Files larger than this are not read.</summary>
    public const long MaxBytes = 1024 * 1024;

    /// <summary><c>NAME=value</c> or <c>export NAME=value</c>.</summary>
    public static string? DotEnv(string text, string name)
    {
        foreach (var line in Lines(text))
        {
            var m = EnvLine().Match(line);
            if (m.Success && string.Equals(m.Groups[1].Value, name, StringComparison.Ordinal))
            {
                return Value(m.Groups[2].Value);
            }
        }

        return null;
    }

    /// <summary>A top-level <c>name: value</c> (not indented); the name in any case, since an app's docs show both.</summary>
    public static string? Yaml(string text, string name)
    {
        foreach (var line in Lines(text))
        {
            var m = YamlLine().Match(line);
            if (m.Success && string.Equals(m.Groups[1].Value, name, StringComparison.OrdinalIgnoreCase))
            {
                return Value(m.Groups[2].Value);
            }
        }

        return null;
    }

    /// <summary>
    /// A key by its dotted path: <c>openai_base_url</c> (before any table) or <c>model_providers.corp.base_url</c> (key <c>base_url</c> in <c>[model_providers.corp]</c>).
    /// <c>{key}</c> in a path is replaced by that top-level key's value first, so Codex's <c>model_providers.{model_provider}.base_url</c> finds the provider in use.
    /// </summary>
    public static string? Toml(string text, string path)
    {
        var at = path.IndexOf('{', StringComparison.Ordinal);
        if (at >= 0 && path.IndexOf('}', at) is var end and > 0)
        {
            if (Toml(text, path[(at + 1)..end]) is not { Length: > 0 } inner)
            {
                return null;
            }

            path = path[..at] + inner + path[(end + 1)..];
        }

        var table = "";
        foreach (var line in Lines(text))
        {
            if (TomlTable().Match(line) is { Success: true } t)
            {
                table = t.Groups[1].Value.Replace("\"", "", StringComparison.Ordinal).Replace("'", "", StringComparison.Ordinal).Trim();
                continue;
            }

            if (TomlKey().Match(line) is { Success: true } k && (table.Length == 0 ? k.Groups[1].Value : table + "." + k.Groups[1].Value) == path)
            {
                return Value(k.Groups[2].Value);
            }
        }

        return null;
    }

    private static IEnumerable<string> Lines(string text) => text.Split('\n').Select(l => l.TrimEnd('\r'));

    /// <summary>The text after the name: quotes removed, or a trailing <c> # comment</c> cut off an unquoted value.</summary>
    private static string? Value(string raw)
    {
        raw = raw.Trim();
        if (raw.Length >= 2 && raw[0] is '"' or '\'' && raw.IndexOf(raw[0], 1) is var close and > 0)
        {
            return raw[1..close];
        }

        var hash = raw.IndexOf(" #", StringComparison.Ordinal);
        raw = (hash >= 0 ? raw[..hash] : raw).Trim();
        return raw.Length == 0 ? null : raw;
    }

    [GeneratedRegex(@"^\s*(?:export\s+)?([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(.*)$", RegexOptions.None, 1000)]
    private static partial Regex EnvLine();

    [GeneratedRegex(@"^([A-Za-z_][A-Za-z0-9_.-]*)\s*:\s*(.*)$", RegexOptions.None, 1000)]
    private static partial Regex YamlLine();

    [GeneratedRegex(@"^\s*\[\s*([^\[\]]+?)\s*\]\s*(?:#.*)?$", RegexOptions.None, 1000)]
    private static partial Regex TomlTable();

    [GeneratedRegex(@"^\s*([A-Za-z0-9_-]+)\s*=\s*(.*)$", RegexOptions.None, 1000)]
    private static partial Regex TomlKey();
}
