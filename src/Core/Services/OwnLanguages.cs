// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// The user's own languages, <c>~/.ai-stackprint/languages/yours/</c>: <c>name.json</c> is a language file like any other (it can be shared as it is),
/// <c>name.source</c> beside it has the texts as they were when it was made. Saves go through a temporary file; a file changed by another program is not written over.
/// </summary>
public sealed class OwnLanguages(string folder, string backups)
{
    /// <summary>The values of the <c>language</c> setting: the computer's language, English, or <see cref="Prefix"/> and an <see cref="OwnLanguage.Id"/>.</summary>
    public const string System = "system", English = EnglishTexts.Locale, Prefix = "yours/";
    private const string Ending = ".json", SourceEnding = ".source";

    public static OwnLanguages Mine => new(Path.Combine(DataFolder.Root, "languages", "yours"), Path.Combine(DataFolder.Backups, "languages"));

    /// <summary>Every file in the folder, by the language's name.</summary>
    public IReadOnlyList<OwnLanguageFile> List()
    {
        try
        {
            return !Directory.Exists(folder) ? [] : [.. Directory.EnumerateFiles(folder, "*" + Ending).Where(p => p.EndsWith(Ending, StringComparison.OrdinalIgnoreCase)).Select(Open)
                .OrderBy(f => f.Language?.Name ?? f.Id, StringComparer.OrdinalIgnoreCase)];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }
    }

    /// <summary>The language a setting names, or null: English (also for the computer's language, which has no file here yet, and for a file that is gone or broken).</summary>
    public OwnLanguage? Chosen(string setting) => setting.StartsWith(Prefix, StringComparison.Ordinal) ? Find(setting[Prefix.Length..]) : null;

    /// <summary>Looked up among the files that are there: an id from a settings file never becomes a path.</summary>
    public OwnLanguage? Find(string id)
    {
        try
        {
            return Directory.Exists(folder) && Directory.EnumerateFiles(folder, "*" + Ending).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == id) is { } path ? Open(path).Language : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    private static OwnLanguageFile Open(string path)
    {
        var id = Path.GetFileNameWithoutExtension(path);
        var changed = File.GetLastWriteTime(path);
        try
        {
            var stamp = ChangeBackups.Stamp(path);
            var (file, error) = ReadFile(path);
            if (file == null)
            {
                return new(id, path, null, error, changed);
            }

            var source = Path.ChangeExtension(path, SourceEnding);
            return new(id, path, new(id, path, file, (File.Exists(source) ? ReadFile(source).File : null) ?? file, stamp), null, changed);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return new(id, path, null, Phrase.Raw(e.Message), changed); }
    }

    /// <summary>A language file from anywhere; one that is too large is not read.</summary>
    public static (LanguageFile? File, Phrase? Error) ReadFile(string path) =>
        new FileInfo(path).Length > LanguageFile.MaxBytes ? (null, Phrase.Of("language.file.tooLarge")) : LanguageFile.Read(File.ReadAllText(path));

    /// <summary>A copy of <paramref name="source"/> under a name of the user's.</summary>
    public OwnLanguage Copy(LanguageFile source, string name)
    {
        var own = Free(name);
        return Make(source with { Name = own, EnglishName = own, Authors = [] }, source);
    }

    /// <summary>A translation into another language: it has no text yet, so all show in English until they are written.</summary>
    public OwnLanguage Start(LanguageLocale language, string name)
    {
        var file = new LanguageFile(language.Locale, Free(name), language.EnglishName, [], new Dictionary<string, LanguageText>());
        return Make(file, file);
    }

    /// <summary>Takes in a file (<see cref="ReadFile"/>) as the user's own; texts this app has no place for are left out.</summary>
    public OwnLanguage Add(LanguageFile file)
    {
        var known = file with { Strings = file.Strings.Where(s => EnglishTexts.All.ContainsKey(s.Key)).ToDictionary(StringComparer.Ordinal), Name = Free(file.Name) };
        return Make(known, known);
    }

    private OwnLanguage Make(LanguageFile file, LanguageFile source)
    {
        Directory.CreateDirectory(folder);
        var slug = Slug(file.Name);
        var id = Numbered(slug, "-", i => File.Exists(PathOf(i)) || File.Exists(Path.ChangeExtension(PathOf(i), SourceEnding)));

        Write(Path.ChangeExtension(PathOf(id), SourceEnding), source);
        Write(PathOf(id), file);
        return new(id, PathOf(id), file, source, ChangeBackups.Stamp(PathOf(id)));
    }

    private string PathOf(string id) => Path.Combine(folder, id + Ending);

    /// <summary>Saves the texts; refused when another program changed the file since it was read.</summary>
    public static void Save(OwnLanguage own)
    {
        if (!File.Exists(own.Path) || ChangeBackups.Stamp(own.Path) != own.Stamp)
        {
            throw new FileChangedException(own.Path);
        }

        Write(own.Path, own.File);
        own.Stamp = ChangeBackups.Stamp(own.Path);
    }

    /// <summary>Writes the language as one file, to share or for a pull request: in the order of the English, so a change shows as only that, and without texts left empty.</summary>
    public static void Export(OwnLanguage own, string path) => Write(path, own.File with
    {
        Strings = EnglishTexts.All.Keys.Where(id => own.Text(id) is { } t && !t.Forms.Values.Any(string.IsNullOrWhiteSpace)).ToDictionary(id => id, id => own.Text(id)!, StringComparer.Ordinal)
    });

    /// <summary>The file name to offer: what a pull request needs (<c>th.json</c>), or the copy's own for another wording of English.</summary>
    public static string ExportName(OwnLanguage own) => (own.Locale == English ? own.Id : own.Locale) + Ending;

    /// <summary>Moves the language to the backups folder; the path it has there.</summary>
    public string Remove(string id, DateTime now)
    {
        var path = List().First(f => f.Id == id).Path;
        var to = Path.Combine(backups, $"{id}-{now:yyyyMMdd-HHmmss-fff}{Ending}");
        Directory.CreateDirectory(backups);
        File.Move(path, to);
        var source = Path.ChangeExtension(path, SourceEnding);
        if (File.Exists(source))
        {
            File.Move(source, Path.ChangeExtension(to, SourceEnding));
        }

        return to;
    }

    private static void Write(string path, LanguageFile file)
    {
        var json = file.ToJson();
        if (LanguageFile.Read(json).Error is { } why)
        {
            throw new SaidException(why);   // never a file that cannot be read again
        }

        var tmp = path + ".tmp";
        File.WriteAllText(tmp, json);
        File.Move(tmp, path, overwrite: true);
    }

    /// <summary>The name, short enough for the file, with a number after it when one of the user's languages has it already.</summary>
    private string Free(string name)
    {
        var used = List().Select(f => f.Language?.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var clean = LanguageFile.Clean(name).Replace('\n', ' ').Trim();
        clean = clean.Length > LanguageFile.MaxName - 4 ? clean[..(LanguageFile.MaxName - 4)].Trim() : clean;
        return Numbered(clean, " ", used.Contains);
    }

    private static string Numbered(string name, string between, Func<string, bool> taken) =>
        !taken(name) ? name : Enumerable.Range(2, int.MaxValue - 2).Select(n => name + between + n).First(n => !taken(n));

    /// <summary>A file name from a name in any language: its latin letters and digits, or "language".</summary>
    private static string Slug(string name)
    {
        var s = string.Join('-', string.Concat(name.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : ' ')).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return s.Length > 0 ? s : "language";
    }
}
