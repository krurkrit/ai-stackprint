// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

namespace AiStackprint.Services;

/// <summary>The variables in a server's definition (<c>${NAME}</c>, <c>${NAME:-default}</c>, <c>${env:NAME}</c>, <c>{env:NAME}</c>, or a whole value <c>$NAME</c>), filled in as its app does.</summary>
internal sealed partial class ServerVariables(string? project, string? plugin)
{
    private readonly List<string> _missing = [], _used = [];

    /// <summary>What has no value here: a variable that is not set, or something only the app can fill in.</summary>
    public IReadOnlyList<string> Missing => _missing;

    /// <summary>The values that came from this computer's environment.</summary>
    public IReadOnlyList<string> Used => _used;

    public string Fill(string text) => Reference().Replace(text, m =>
    {
        var name = new[] { "name", "env", "whole" }.Select(g => m.Groups[g]).First(g => g.Success).Value;
        return Of(name, m.Groups["default"].Success ? m.Groups["default"].Value : null);
    });

    public string Of(string name) => Of(name, null);

    private string Of(string name, string? otherwise)
    {
        var folder = name switch
        {
            "CLAUDE_PLUGIN_ROOT" or "extensionPath" or "__dirname" => plugin,
            "CLAUDE_PROJECT_DIR" or "workspaceFolder" or "workspacePath" => project,
            "userHome" => PathUtil.Home,
            "/" or "pathSeparator" => Path.DirectorySeparatorChar.ToString(),
            _ => null
        };
        if (folder != null)
        {
            return folder;
        }

        var variable = name.StartsWith("env:", StringComparison.OrdinalIgnoreCase) ? name[4..] : name;
        if (Environment.GetEnvironmentVariable(variable) is { Length: > 0 } value)
        {
            _used.Add(value);
            return value;
        }

        if (otherwise != null)
        {
            return otherwise;
        }

        if (!_missing.Contains(variable))
        {
            _missing.Add(variable);
        }

        return "";
    }

    [GeneratedRegex(@"\$\{(?<name>[^}:]+(?::(?!-)[^}]*)?)(?::-(?<default>[^}]*))?\}|\{env:(?<env>[^}]+)\}|^\$(?<whole>[A-Za-z_][A-Za-z0-9_]*)$")]
    private static partial Regex Reference();
}
