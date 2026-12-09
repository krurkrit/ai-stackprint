// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;

namespace AiStackprint.Services;

/// <summary>How one file of a skill folder stands between two versions.</summary>
public enum SetupFileState { Same, Changed, OnlyLeft, OnlyRight }

public sealed record SetupFile(string Name, SetupFileState State);

/// <summary>The files of two copies of a skill, SKILL.md first, changed ones before the same ones. At most 300 files, hidden folders skipped.</summary>
public static class SetupFiles
{
    private const int MaxFiles = 300;

    public static IReadOnlyList<SetupFile> Compare(string left, string right)
    {
        var a = Hashes(left);
        var b = Hashes(right);
        return [.. a.Keys.Union(b.Keys).Select(name => new SetupFile(name, !b.TryGetValue(name, out var other) ? SetupFileState.OnlyLeft : !a.TryGetValue(name, out var mine) ? SetupFileState.OnlyRight
                : mine == other ? SetupFileState.Same : SetupFileState.Changed))
            .OrderBy(f => f.Name != "SKILL.md").ThenBy(f => f.State == SetupFileState.Same).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)];
    }

    private static Dictionary<string, string> Hashes(string folder)
    {
        var hashes = new Dictionary<string, string>();
        try
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Take(MaxFiles))
            {
                var rel = Path.GetRelativePath(folder, file).Replace('\\', '/');
                if (!rel.Split('/').Any(p => p.StartsWith('.')))
                {
                    hashes[rel] = new FileInfo(file).Length > (4 << 20) ? "size " + new FileInfo(file).Length : Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // what could be read is compared
        }

        return hashes;
    }
}
