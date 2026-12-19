// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>A file <see cref="SetupSync"/> will write: where, and the whole new text.</summary>
/// <param name="Original">What the file held when it was read; null: not checked. A file that holds something else now is not written.</param>
public sealed record SetupWrite(string File, string Text, string? Original = null);

/// <summary>
/// Copying one change of the side-by-side diff to the other side (<see cref="Apply"/>, in memory), and writing the result to disk after the user confirmed
/// (<see cref="Write"/>: each file is copied to <c>backups/sync-…</c> first; one that changed on disk since it was read is refused).
/// </summary>
public static partial class SetupSync
{
    /// <summary>
    /// The new text of one side after copying <paramref name="block"/> across from the other (<paramref name="toRight"/>: left → right).
    /// Every other change keeps this side's own lines.
    /// </summary>
    public static string Apply(IReadOnlyList<DiffRow> rows, int block, bool toRight)
    {
        var lines = new List<string>();
        foreach (var r in rows)
        {
            var take = r.Block == block ? (toRight ? r.Left : r.Right) : (toRight ? r.Right : r.Left);
            if (take != null)
            {
                lines.Add(take);
            }
        }

        return string.Join('\n', lines);
    }

    /// <summary>The app's own User instruction file, whether it exists or not; null when it has none (a rules folder does not count).</summary>
    public static string? InstructionsFile(AppDefinition d) => d.Configs
        .Where(c => c.Kind == "instructions" && c.Level == "User" && Path.HasExtension(c.Path) && PathUtil.OsMatches(c.Os))
        .Select(c => PathUtil.Expand(c.Path)).FirstOrDefault();

    /// <summary>Copies a file to a place where there is none (an <see cref="IOException"/> when there is one): nothing is replaced. Recorded, so History can remove it again.</summary>
    public static void Create(string source, string file, ChangeNote note, string backups)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.Copy(source, file, false);
        ChangeBackups.Note(backups, ChangeKind.Sync, note, DateTime.Now, [new ChangeEntry(file, null, ChangeBackups.Stamp(file))]);
    }

    /// <summary>The text as the file had it: the line ending and the final newline of <paramref name="original"/> kept.</summary>
    public static string Restyle(string text, string? original)
    {
        var o = original ?? "";
        var body = text.Length > 0 && (o.Length == 0 || o.EndsWith('\n')) ? text + "\n" : text;
        return o.Contains("\r\n") ? body.Replace("\n", "\r\n") : body;
    }

    /// <summary>
    /// Writes each file after backing the old one up under <paramref name="backups"/>/sync-&lt;stamp&gt;/, with a record that <see cref="ChangeBackups.Restore"/> reads
    /// (<paramref name="apps"/>, <paramref name="item"/> and <paramref name="what"/> say what was written). Returns the backup folder.
    /// </summary>
    public static string Write(IReadOnlyList<SetupWrite> writes, string backups, Func<DateTime>? now = null, string apps = "", string item = "", string what = "")
    {
        if (writes.FirstOrDefault(w => w.Original != null && File.Exists(w.File) && File.ReadAllText(w.File) != w.Original) is { } changed)
        {
            throw new IOException($"{changed.File} changed since it was read. Nothing was written.");
        }

        var when = now?.Invoke() ?? DateTime.Now;
        var folder = ChangeBackups.NewFolder(backups, ChangeKind.Sync, when);
        var entries = new List<ChangeEntry>();
        var n = 0;
        foreach (var w in writes)
        {
            var copy = ChangeBackups.Keep(w.File, folder, ++n);
            Directory.CreateDirectory(Path.GetDirectoryName(w.File)!);
            File.WriteAllText(w.File, w.Text, new UTF8Encoding(false));
            entries.Add(new ChangeEntry(w.File, copy, ChangeBackups.Stamp(w.File)));
        }

        ChangeBackups.Save(new ChangeRecord(when, apps, item, what, entries) { Kind = ChangeKind.Sync, Folder = folder });
        return folder;
    }
}
