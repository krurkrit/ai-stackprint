// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;

namespace AiStackprint.Services;

/// <summary>How a row of the side-by-side diff differs.</summary>
public enum DiffKind { Same, Changed, Added, Removed }

/// <param name="Number">The line number in the left file; null for a line only the right has (the left shows where it would go).</param>
/// <param name="Left">Null: the left has no line here (<see cref="DiffKind.Added"/>).</param>
/// <param name="Right">Null: the right has no line here (<see cref="DiffKind.Removed"/>).</param>
/// <param name="Block">The number of the group of changed rows the row belongs to; -1 for an unchanged row.</param>
/// <param name="RightNumber">The line number in the right file; null for a line only the left has.</param>
public sealed record DiffRow(DiffKind Kind, int? Number, string? Left, string? Right, int Block, int? RightNumber = null);

/// <summary>A line diff of two texts, side by side as in an IDE's differences viewer. Longer than <see cref="Max"/> lines: one note instead.</summary>
public static class SetupDiff
{
    public const int Max = 1500;
    private const long MaxBytes = 1 << 20;

    /// <summary>
    /// The rows of the two texts side by side. A run of removed lines followed by added ones is paired line by line as changed rows; what is left over is
    /// removed or added. An unchanged row has the same text on both sides.
    /// </summary>
    public static IReadOnlyList<DiffRow> Aligned(string? left, string? right)
    {
        var ops = Ops(Split(left), Split(right));
        if (ops == null)
        {
            return [new DiffRow(DiffKind.Same, 1, "Too long to compare here.", "Too long to compare here.", -1, 1)];
        }

        var rows = new List<DiffRow>();
        int number = 0, rightNumber = 0, block = -1, i = 0;
        while (i < ops.Count)
        {
            if (ops[i].Op == ' ')
            {
                rows.Add(new DiffRow(DiffKind.Same, ++number, ops[i].Text, ops[i].Text, -1, ++rightNumber));
                i++;
                continue;
            }

            block++;
            var removed = new List<string>();
            var added = new List<string>();
            for (; i < ops.Count && ops[i].Op != ' '; i++)
            {
                (ops[i].Op == '-' ? removed : added).Add(ops[i].Text);
            }

            for (var k = 0; k < Math.Max(removed.Count, added.Count); k++)
            {
                var l = k < removed.Count ? removed[k] : null;
                var r = k < added.Count ? added[k] : null;
                rows.Add(new DiffRow(l == null ? DiffKind.Added : r == null ? DiffKind.Removed : DiffKind.Changed, l == null ? null : ++number, l, r, block, r == null ? null : ++rightNumber));
            }
        }

        return rows;
    }

    /// <summary>A text as <see cref="Aligned"/> compares it: line breaks as \n, no space at the end of a line, no empty lines at the end.</summary>
    public static string Clean(string? text) => text == null ? "" : SetupCompare.Normal(text);

    /// <summary>The number of lines <see cref="Aligned"/> would compare in a text.</summary>
    public static int Count(string? text) => Split(text).Length;

    /// <summary>The file holds bytes that are not text (a zero byte in its first 8 KB): it is compared by content and copied as it is, never shown as text.</summary>
    public static bool IsBinary(string? path, string? relative = null)
    {
        try
        {
            var file = path != null && Directory.Exists(path) ? Path.Combine(path, relative ?? "SKILL.md") : path;
            if (file == null || !File.Exists(file))
            {
                return false;
            }

            using var s = File.OpenRead(file);
            var buffer = new byte[8192];
            return buffer.AsSpan(0, s.Read(buffer, 0, buffer.Length)).Contains((byte)0);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>The same diff as lines: "- " only in the first, "+ " only in the second, "  " in both.</summary>
    public static IReadOnlyList<string> Lines(string? first, string? second)
    {
        var a = Split(first);
        var b = Split(second);
        return Ops(a, b) is { } ops ? [.. ops.Select(o => (o.Op == ' ' ? "  " : o.Op + " ") + o.Text)] : [$"Too long to compare here ({a.Length:N0} and {b.Length:N0} lines)."];
    }

    private static List<(char Op, string Text)>? Ops(string[] a, string[] b)
    {
        if (a.Length > Max || b.Length > Max)
        {
            return null;
        }

        var len = new int[a.Length + 1, b.Length + 1];
        for (var i = a.Length - 1; i >= 0; i--)
        {
            for (var j = b.Length - 1; j >= 0; j--)
            {
                len[i, j] = a[i] == b[j] ? len[i + 1, j + 1] + 1 : Math.Max(len[i + 1, j], len[i, j + 1]);
            }
        }

        var ops = new List<(char, string)>();
        int x = 0, y = 0;
        while (x < a.Length || y < b.Length)
        {
            if (x < a.Length && y < b.Length && a[x] == b[y])
            {
                ops.Add((' ', a[x++]));
                y++;
            }
            else if (x < a.Length && (y == b.Length || len[x + 1, y] >= len[x, y + 1]))
            {
                ops.Add(('-', a[x++]));
            }
            else
            {
                ops.Add(('+', b[y++]));
            }
        }

        return ops;
    }

    private static string[] Split(string? text) => string.IsNullOrEmpty(text) ? [] : SetupCompare.Normal(text).Split('\n');

    /// <summary>The text of a file (or of a skill folder's SKILL.md) for <see cref="Aligned"/>; null when there is none to read.</summary>
    public static string? Read(string? path, string? relative = null)
    {
        try
        {
            var file = path != null && Directory.Exists(path) ? Path.Combine(path, relative ?? "SKILL.md") : path;
            return file != null && File.Exists(file) && new FileInfo(file).Length <= MaxBytes ? File.ReadAllText(file, Encoding.UTF8) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>A server's command line as lines (the command, then each argument), so a changed argument shows as one changed line.</summary>
    public static string ServerText(string? what) => string.Join('\n', (what ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
