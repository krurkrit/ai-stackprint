// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;
using System.Text;

namespace AiStackprint.Services;

/// <summary>Git's id of a folder's content, computed here without git, to tell whether an installed skill still is what was installed.</summary>
public static class GitTree
{
    private const int MaxFiles = 2000;
    private const long MaxFile = 16L << 20;

    /// <summary>Files written this long after the tool finished were changed by someone else.</summary>
    private static readonly TimeSpan _slack = TimeSpan.FromMinutes(5);

    /// <summary>
    /// How many files of an installed skill have your own changes: none when the folder's id is the recorded one. A folder can differ with no change of yours
    /// (Windows does not keep a script's executable mark, which is part of the id), so then the files written after the install are counted; a file only deleted or
    /// renamed shows in its folder's time and counts as one. Null: cannot be told, also for a skill the tool keeps as a copy in each app's folder.
    /// </summary>
    public static int? Changes(ToolSkill skill)
    {
        try
        {
            if (skill.Copies)
            {
                return null;
            }

            if (skill.Hash != null && Hash(skill.Folder) == skill.Hash)
            {
                return 0;
            }

            if (skill.UpdatedUtc is not { } at)
            {
                return null;
            }

            var root = new DirectoryInfo(skill.Folder);
            var inside = root.EnumerateFileSystemInfos("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint }).ToList();
            var files = inside.OfType<FileInfo>().Count(f => f.LastWriteTimeUtc > at + _slack);
            return files > 0 ? files : inside.OfType<DirectoryInfo>().Append(root).Any(d => d.LastWriteTimeUtc > at + _slack) ? 1 : 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The id of a folder with every file an ordinary one; null when it holds a link (never followed), too much to be a skill, or nothing.</summary>
    public static string? Hash(string folder)
    {
        var left = MaxFiles;
        return Tree(new(folder), ref left) is { } id && left >= 0 ? Convert.ToHexStringLower(id) : null;
    }

    /// <summary>A folder's id; null for one with no files, which git does not record. <paramref name="left"/> goes below zero when no id can be given.</summary>
    private static byte[]? Tree(DirectoryInfo folder, ref int left)
    {
        var entries = new List<(byte[] Order, byte[] Row)>();
        foreach (var e in folder.EnumerateFileSystemInfos())
        {
            if (e.Attributes.HasFlag(FileAttributes.ReparsePoint) || e is FileInfo { Length: > MaxFile } || --left < 0)
            {
                left = -1;
                return null;
            }

            var dir = e as DirectoryInfo;
            var id = dir != null ? Tree(dir, ref left) : Id("blob", File.ReadAllBytes(e.FullName));
            if (left < 0)
            {
                return null;
            }

            if (id != null)
            {
                entries.Add((Encoding.UTF8.GetBytes(e.Name + (dir != null ? "/" : "")), [.. Encoding.UTF8.GetBytes((dir != null ? "40000 " : "100644 ") + e.Name + "\0"), .. id]));
            }
        }

        entries.Sort((a, b) => a.Order.AsSpan().SequenceCompareTo(b.Order));   // git's order: by bytes, a folder as if its name ended with a slash
        return entries.Count == 0 ? null : Id("tree", [.. entries.SelectMany(e => e.Row)]);
    }

#pragma warning disable CA5350, S4790 // git names its objects by SHA-1; nothing here relies on it for security
    private static byte[] Id(string kind, byte[] content) => SHA1.HashData([.. Encoding.ASCII.GetBytes($"{kind} {content.Length}\0"), .. content]);
#pragma warning restore CA5350, S4790
}
