// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace AiStackprint.Services;

/// <summary>
/// Your own changes in a clone, read from its index file without running git: how many tracked files are changed or gone. A file whose size and time match
/// the index is taken as unchanged (as git does); any other is hashed as git hashes it, also with its line endings as git stores them (CRLF → LF).
/// Index versions 2 and 3 are read; version 4 and anything unexpected count as "cannot tell". Untracked files do not count: a pull leaves them alone.
/// </summary>
public static class GitIndex
{
    private const int MaxEntries = 5000;
    private const long MaxHashed = 16L << 20;

    /// <summary>The number of tracked files that differ from the commit's, or null when the index cannot be read.</summary>
    public static int? Changes(GitRepo repo)
    {
        try
        {
            var data = File.ReadAllBytes(Path.Combine(repo.GitDir, "index"));
            if (data.Length < 12 || Encoding.ASCII.GetString(data, 0, 4) != "DIRC")
            {
                return null;
            }

            var version = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(4));
            var count = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(8));
            if (version is not (2 or 3) || count > MaxEntries)
            {
                return null;
            }

            var changed = 0;
            var at = 12;
            for (var n = 0; n < count; n++)
            {
                if (Entry(data, ref at) is not { } e)
                {
                    return null;
                }

                if (e.Stage != 0 || Changed(Path.Combine(repo.Folder, e.Path.Replace('/', Path.DirectorySeparatorChar)), e))
                {
                    changed++;
                }
            }

            return changed;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private sealed record IndexEntry(string Path, uint Mtime, uint Mode, uint Size, byte[] Sha, int Stage);

    private static IndexEntry? Entry(byte[] d, ref int at)
    {
        const int Fixed = 62;
        if (at + Fixed > d.Length)
        {
            return null;
        }

        var s = d.AsSpan(at);
        var flags = BinaryPrimitives.ReadUInt16BigEndian(s[60..]);
        var extended = (flags & 0x4000) != 0 ? 2 : 0;
        var start = at + Fixed + extended;
        var end = Array.IndexOf(d, (byte)0, start);
        if (end < 0)
        {
            return null;
        }

        var e = new IndexEntry(Encoding.UTF8.GetString(d, start, end - start), BinaryPrimitives.ReadUInt32BigEndian(s[8..]), BinaryPrimitives.ReadUInt32BigEndian(s[24..]),
            BinaryPrimitives.ReadUInt32BigEndian(s[36..]), s[40..60].ToArray(), (flags >> 12) & 3);
        at += (Fixed + extended + (end - start) + 8) / 8 * 8;   // padded with 1 to 8 NULs to a multiple of 8
        return e;
    }

    private static bool Changed(string file, IndexEntry e)
    {
        var type = e.Mode >> 12;
        if (type is 0b1010 or 0b1110)
        {
            return false;   // a link or a submodule: not a file of this folder
        }

        if (!File.Exists(file))
        {
            return true;
        }

        var info = new FileInfo(file);
        if (info.Length == e.Size && (uint)new DateTimeOffset(info.LastWriteTimeUtc).ToUnixTimeSeconds() == e.Mtime)
        {
            return false;
        }

        if (info.Length > MaxHashed)
        {
            return info.Length != e.Size;
        }

        var bytes = File.ReadAllBytes(file);
        return !BlobSha(bytes).AsSpan().SequenceEqual(e.Sha) && !BlobSha(Lf(bytes)).AsSpan().SequenceEqual(e.Sha);
    }

    /// <summary>The id git gives a file's content: SHA-1 of "blob &lt;length&gt;\0" and the content.</summary>
    internal static byte[] BlobSha(byte[] content)
    {
#pragma warning disable CA5350, S4790 // git's own object id, compared only: not used for security
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
#pragma warning restore CA5350, S4790
        sha.AppendData(Encoding.ASCII.GetBytes($"blob {content.Length}\0"));
        sha.AppendData(content);
        return sha.GetHashAndReset();
    }

    private static byte[] Lf(byte[] b)
    {
        var o = new List<byte>(b.Length);
        for (var i = 0; i < b.Length; i++)
        {
            if (!(b[i] == '\r' && i + 1 < b.Length && b[i + 1] == '\n'))
            {
                o.Add(b[i]);
            }
        }

        return [.. o];
    }
}
