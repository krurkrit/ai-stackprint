// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

namespace AiStackprint.Services;

/// <summary>How the latest version stands against the installed one.</summary>
public enum VersionOrder
{
    /// <summary>The latest is newer: an update is available.</summary>
    Newer,
    /// <summary>Both name the same version.</summary>
    Same,
    /// <summary>The installed one is newer than the latest the source knows (a pre-release, a local build).</summary>
    Older,
    /// <summary>They cannot be put in order (commit hashes, free text) and are not equal.</summary>
    Different
}

/// <summary>
/// Compares version texts as packages write them: 1.2.3, v1.2.3, 2026.4.0, 1.2.3-beta.1 (a pre-release is older than its release),
/// 1.2.3+build (build metadata is ignored). Anything else (a commit hash) is only equal or different; a short hash equals the full hash it abbreviates.
/// </summary>
public static class Versions
{
    public static VersionOrder Compare(string? installed, string? latest)
    {
        var (a, b) = (Parse(installed), Parse(latest));
        if (a == null || b == null)
        {
            return SameText(installed?.Trim(), latest?.Trim()) ? VersionOrder.Same : VersionOrder.Different;
        }

        var n = Math.Max(a.Numbers.Length, b.Numbers.Length);
        for (var i = 0; i < n; i++)
        {
            var (x, y) = (i < a.Numbers.Length ? a.Numbers[i] : 0, i < b.Numbers.Length ? b.Numbers[i] : 0);
            if (x != y)
            {
                return y > x ? VersionOrder.Newer : VersionOrder.Older;
            }
        }

        return Pre(a.Tags, b.Tags) switch { < 0 => VersionOrder.Newer, > 0 => VersionOrder.Older, _ => VersionOrder.Same };
    }

    /// <summary>Equal text, or two commit hashes where one is the short form of the other (a7 or more hex digits: git's own abbreviations).</summary>
    private static bool SameText(string? a, string? b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return a is { Length: >= 7 } && b is { Length: >= 7 } && a.All(char.IsAsciiHexDigit) && b.All(char.IsAsciiHexDigit)
            && (a.StartsWith(b, StringComparison.OrdinalIgnoreCase) || b.StartsWith(a, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The latest is newer than the installed one.</summary>
    public static bool IsNewer(string? installed, string? latest) => Compare(installed, latest) == VersionOrder.Newer;

    private sealed record Parsed(long[] Numbers, string[] Tags);

    private static Parsed? Parse(string? text)
    {
        var t = text?.Trim().TrimStart('v', 'V');
        if (string.IsNullOrEmpty(t))
        {
            return null;
        }

        t = t.Split('+')[0];
        var dash = t.IndexOf('-');
        var core = dash < 0 ? t : t[..dash];
        var parts = core.Split('.');
        if (parts.Length is 0 or > 4 || !parts.All(p => p.Length is > 0 and <= 9 && p.All(char.IsAsciiDigit)))
        {
            return null;
        }

        return new([.. parts.Select(p => long.Parse(p, CultureInfo.InvariantCulture))], dash < 0 ? [] : t[(dash + 1)..].Split('.'));
    }

    /// <summary>Pre-release order: none is newer than any; else identifier by identifier, numbers as numbers and before text.</summary>
    private static int Pre(string[] a, string[] b)
    {
        if (a.Length == 0 || b.Length == 0)
        {
            return a.Length == b.Length ? 0 : a.Length == 0 ? 1 : -1;
        }

        for (var i = 0; i < Math.Min(a.Length, b.Length); i++)
        {
            var (an, bn) = (long.TryParse(a[i], CultureInfo.InvariantCulture, out var x), long.TryParse(b[i], CultureInfo.InvariantCulture, out var y));
            var c = an && bn ? x.CompareTo(y) : an ? -1 : bn ? 1 : string.CompareOrdinal(a[i], b[i]);
            if (c != 0)
            {
                return c;
            }
        }

        return a.Length.CompareTo(b.Length);
    }
}
