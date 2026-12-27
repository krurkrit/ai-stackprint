// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace AiStackprint.Services;

/// <summary>
/// The languages of this project: the ones in the list (<see cref="LanguageList"/>) and the files downloaded from it, <c>~/.ai-stackprint/languages/th.json</c>, kept as the bytes GitHub
/// sent, so their hash says whether the list has another version. The user's own are <see cref="OwnLanguages"/>.
/// </summary>
public sealed class LanguagePacks(string folder, string listFile, string backups, LanguageList builtIn)
{
    private const string Ending = ".json";

    /// <summary>What a file says, kept until the file changes: the page and the marks ask for it again and again.</summary>
    private static readonly ConcurrentDictionary<string, (long Size, DateTime Changed, Facts Facts)> _seen = new(StringComparer.Ordinal);

    private sealed record Facts(string Sha256, string Name, string EnglishName, int Usable, Phrase? Error);

    public static LanguagePacks Mine => new(Path.Combine(DataFolder.Root, "languages"), Path.Combine(DataFolder.Cache, "languages.json"), Path.Combine(DataFolder.Backups, "languages"), LanguageList.BuiltIn);

    /// <summary>The list read last, or null: never read, or damaged.</summary>
    internal LanguageList? ReadList()
    {
        try { return File.Exists(listFile) ? LanguageList.Read(File.ReadAllText(listFile)).List : null; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    internal void SaveList(byte[] json) => Write(listFile, json);

    /// <summary>Every language offered or here, by its English name.</summary>
    public IReadOnlyList<LanguagePack> List()
    {
        var offered = LanguageList.Newer(builtIn, ReadList()).Languages;
        var here = Files();
        return [.. offered.Select(o => Pack(o.Id, o, here.GetValueOrDefault(o.Id))).Concat(here.Where(h => offered.All(o => o.Id != h.Key)).Select(h => Pack(h.Key, null, h.Value)))
            .OrderBy(p => p.EnglishName, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Id, StringComparer.Ordinal)];
    }

    /// <summary>The downloaded languages GitHub has another version of.</summary>
    public IReadOnlyList<LanguagePack> Updates() => Files().Count == 0 ? [] : [.. List().Where(p => p.Newer)];

    /// <summary>The downloaded language a setting names, or null: English. Looked up among the files that are there, so a setting never becomes a path.</summary>
    public LanguageFile? Find(string id)
    {
        try { return Files().GetValueOrDefault(id) is { } path ? OwnLanguages.ReadFile(path).File : null; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>The file on this computer is the one the list describes.</summary>
    internal bool Has(LanguageEntry entry) => Files().GetValueOrDefault(entry.Id) is { } path && Look(path) is { Error: null } f && f.Sha256 == entry.Sha256;

    internal void Save(LanguageEntry entry, byte[] file) => Write(Path.Combine(folder, entry.File), file);

    /// <summary>Moves a downloaded language to the backups folder; the path it has there.</summary>
    public string Remove(string id, DateTime now)
    {
        var to = Path.Combine(backups, $"{id}-{now:yyyyMMdd-HHmmss-fff}{Ending}");
        Directory.CreateDirectory(backups);
        File.Move(Files().GetValueOrDefault(id) ?? throw new FileNotFoundException(null, id + Ending), to);
        return to;
    }

    private Dictionary<string, string> Files()
    {
        try
        {
            return !Directory.Exists(folder) ? [] : Directory.EnumerateFiles(folder, "*" + Ending).Where(p => LanguageList.LocaleOf(Path.GetFileName(p)) != null)
                .Select(p => (Id: Path.GetFileNameWithoutExtension(p), Path: p)).Where(p => p.Id != EnglishTexts.Locale).ToDictionary(p => p.Id, p => p.Path, StringComparer.Ordinal);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }
    }

    private static LanguagePack Pack(string id, LanguageEntry? offered, string? path)
    {
        if (path == null)
        {
            return new(id, offered!.Name, offered.EnglishName, Math.Min(offered.Texts, EnglishTexts.All.Count), offered, null, null, false);   // the English on GitHub can have more texts than this version
        }

        var f = Look(path);
        return f.Error == null
            ? new(id, f.Name, f.EnglishName, f.Usable, offered, path, null, offered != null && offered.Sha256 != f.Sha256)
            : new(id, offered?.Name ?? id, offered?.EnglishName ?? id, 0, offered, path, f.Error, false);
    }

    private static Facts Look(string path)
    {
        try
        {
            var info = new FileInfo(path);
            if (_seen.TryGetValue(path, out var seen) && seen.Size == info.Length && seen.Changed == info.LastWriteTimeUtc)
            {
                return seen.Facts;
            }

            var (file, error) = OwnLanguages.ReadFile(path);
            var facts = file == null ? new Facts("", "", "", 0, error)
                : new Facts(Hash(File.ReadAllBytes(path)), file.Name, file.EnglishName, file.Strings.Count - LanguageChecks.Run(file, EnglishTexts.All).Count, null);
            _seen[path] = (info.Length, info.LastWriteTimeUtc, facts);
            return facts;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return new("", "", "", 0, Phrase.Raw(e.Message)); }
    }

    internal static string Hash(byte[] file) => Convert.ToHexStringLower(SHA256.HashData(file));

    private static void Write(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllBytes(tmp, bytes);
        File.Move(tmp, path, overwrite: true);
    }
}
