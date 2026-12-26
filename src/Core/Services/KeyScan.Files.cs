// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;
using System.Text.RegularExpressions;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>Reading files for <see cref="KeyScan"/>: JSON property paths, .env and YAML lines, shell profiles. A value is never returned.</summary>
public sealed partial class KeyScan
{
    private const long MaxBytes = 1 << 20;   // a settings or profile file is small; a larger one is not read
    private static readonly TimeSpan _regexTimeout = TimeSpan.FromSeconds(1);

    /// <summary>The shell profiles where a variable is often exported: bash and zsh, and PowerShell's own profile files.</summary>
    private IEnumerable<string> Profiles()
    {
        string[] shells = [".zshrc", ".bashrc", ".bash_profile", ".profile"];
        string[] powerShell = windows
            ? ["Documents/PowerShell/Microsoft.PowerShell_profile.ps1", "Documents/WindowsPowerShell/Microsoft.PowerShell_profile.ps1"]
            : [".config/powershell/Microsoft.PowerShell_profile.ps1"];
        return shells.Concat(powerShell).Select(p => Expand("~/" + p));
    }

    /// <summary>Each property path that holds something: a key written as text there is plain text, a reference such as $VAR or {env:VAR} is not.</summary>
    private IEnumerable<KeyFinding> Json(KeySource s)
    {
        if (s.Path == null || Read(Expand(s.Path)) is not { } text)
        {
            return [];
        }

        try
        {
            using var doc = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var found = new List<KeyFinding>();
            foreach (var name in s.Names)
            {
                if (Walk(doc.RootElement, name) is not { } e || e.ValueKind is JsonValueKind.Null || (e.ValueKind == JsonValueKind.String && e.GetString() is ""))
                {
                    continue;
                }

                var plain = s.Secret && e.ValueKind == JsonValueKind.String && !IsReference(e.GetString()!);
                found.Add(new(name, Expand(s.Path), 0, Phrase.Of("keys.where.settings"), plain));
            }

            return found;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static JsonElement? Walk(JsonElement root, string path)
    {
        var e = root;
        foreach (var part in path.Split('.'))
        {
            if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(part, out e))
            {
                return null;
            }
        }

        return e;
    }

    private static bool IsReference(string value) => value.StartsWith('$') || value.StartsWith("{env:", StringComparison.Ordinal) || value.StartsWith("{file:", StringComparison.Ordinal);

    /// <summary>Each name with a matching line (.env NAME=…, YAML name: …); what follows the name is matched, never captured.</summary>
    private IEnumerable<KeyFinding> Lines(KeySource s, Phrase where, Func<string, string> pattern)
    {
        if (s.Path == null)
        {
            return [];
        }

        var path = Expand(s.Path);
        return s.Names.Select(n => (n, line: FirstLine(path, pattern(Regex.Escape(n)))))
            .Where(f => f.line > 0)
            .Select(f => new KeyFinding(f.n, path, f.line, where, s.Secret))
            .ToList();
    }

    /// <summary>The 1-based number of the first line that matches, or 0.</summary>
    private int FirstLine(string path, string pattern)
    {
        if (!_lines.TryGetValue(path, out var lines))
        {
            lines = Read(path)?.Split('\n') ?? [];
            _lines[path] = lines;
        }

        var regex = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, _regexTimeout);
        for (var i = 0; i < lines.Length; i++)
        {
            if (regex.IsMatch(lines[i]))
            {
                return i + 1;
            }
        }

        return 0;
    }

    private static string? Read(string path)
    {
        try
        {
            var file = new FileInfo(path);
            return file.Exists && file.Length <= MaxBytes ? File.ReadAllText(path) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
