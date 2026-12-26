// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Diagnostics;
using System.Globalization;
using System.Text;

using AiStackprint.Services;

namespace AiStackprint.Languages;

/// <summary>Reads files straight from git's store: nothing of a pull request is written to disk or run.</summary>
internal static class Repository
{
    /// <summary>What <paramref name="to"/> changes against <paramref name="from"/>. Only language files of a usable size are read.</summary>
    public static List<ChangedFile> Changes(string from, string to) => [.. Parse(Encoding.UTF8.GetString(Git("diff", "--raw", "--no-abbrev", "--no-renames", "-z", from, to))).Select(Read)];

    /// <summary>The language files of <paramref name="commit"/>, each with the last commit that changed it.</summary>
    public static List<PublishedFile> Languages(string commit) =>
        [.. Text("ls-tree", "-z", "--name-only", commit, LanguagePath.Folder).Split('\0', StringSplitOptions.RemoveEmptyEntries).Where(p => LanguagePath.Locale(p) != null).Select(p =>
        {
            var last = Text("log", "-1", "--format=%H %ct", commit, "--", p).Trim().Split(' ');
            var day = DateTimeOffset.FromUnixTimeSeconds(long.Parse(last[1], CultureInfo.InvariantCulture)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return new PublishedFile(p, Git("cat-file", "blob", $"{commit}:{p}"), last[0], day);
        })];

    /// <summary>git's raw list: <c>:mode mode id id status</c>, then the path, each ended by a zero.</summary>
    internal static IEnumerable<(char Status, string Path, string Mode, string Before, string After)> Parse(string raw)
    {
        var parts = raw.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i + 1 < parts.Length; i += 2)
        {
            var f = parts[i].TrimStart(':').Split(' ');
            yield return (f[4][0], parts[i + 1], f[1], f[2], f[3]);
        }
    }

    private static ChangedFile Read((char Status, string Path, string Mode, string Before, string After) c)
    {
        var language = LanguagePath.Locale(c.Path) != null && c.Mode is "100644" or "100755";
        var size = language && c.Status != 'D' ? Size(c.After) : 0;
        return new(c.Status, c.Path, c.Mode, size, language && c.Status == 'M' && Size(c.Before) <= LanguageFile.MaxBytes ? Git("cat-file", "blob", c.Before) : null,
            language && c.Status != 'D' && size <= LanguageFile.MaxBytes ? Git("cat-file", "blob", c.After) : null);
    }

    private static long Size(string id) => long.Parse(Text("cat-file", "-s", id), CultureInfo.InvariantCulture);

    private static string Text(params string[] args) => Encoding.UTF8.GetString(Git(args));

    private static byte[] Git(params string[] args)
    {
#pragma warning disable S4036 // git is where the machine that runs the check has it
        using var p = Process.Start(new ProcessStartInfo("git", args) { RedirectStandardOutput = true })!;
#pragma warning restore S4036
        using var all = new MemoryStream();
        p.StandardOutput.BaseStream.CopyTo(all);
        p.WaitForExit();
        return p.ExitCode == 0 ? all.ToArray() : throw new InvalidOperationException($"git {args[0]} failed ({p.ExitCode}).");
    }
}
