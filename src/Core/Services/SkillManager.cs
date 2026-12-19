// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// The only code that changes skill folders, and only on an explicit user action.
/// Install copies a skill folder into an app's skills root. Remove moves the folder to a backup, never deletes it.
/// </summary>
public static class SkillManager
{
    /// <summary>Folder that receives new skills for an app at a level, or null when the app has no folder-style skills root there.</summary>
    public static string? TargetRoot(AppDefinition d, string level, string? project)
    {
        if (level == "Project")
        {
            return project == null ? null : d.Skills.Where(r => Scanner.InProject(r.Level) && Fits(r))
                .Select(r => Path.Combine(project, r.Path.Replace('/', Path.DirectorySeparatorChar))).FirstOrDefault();
        }

        if (level != "User")
        {
            return null;
        }

        return d.SharedSkills is { } shared ? PathUtil.Expand(shared) : d.Skills.Where(r => r.Level == "User" && Fits(r)).Select(r => PathUtil.Expand(r.Path)).FirstOrDefault();

        static bool Fits(SkillSource r) => r.Layout == "skill-folders" && !r.Bundled && PathUtil.OsMatches(r.Os);
    }

    /// <summary>
    /// Copies <paramref name="source"/> (a folder containing SKILL.md) to targetRoot/name and records it (<paramref name="kind"/>: <see cref="ChangeKind.SkillAdd"/>,
    /// or <see cref="ChangeKind.Sync"/> for an Agents sync copy), so History can remove it again. Returns the new folder.
    /// </summary>
    public static string Install(string source, string targetRoot, ChangeNote note, string kind = ChangeKind.SkillAdd, string? backups = null)
    {
        if (!File.Exists(Path.Combine(source, "SKILL.md")))
        {
            throw new InvalidOperationException("The folder has no SKILL.md.");
        }

        var dest = Path.Combine(targetRoot, Path.GetFileName(source.TrimEnd('/', '\\')));
        if (Directory.Exists(dest) || File.Exists(dest))
        {
            throw new InvalidOperationException($"A skill named \"{Path.GetFileName(dest)}\" already exists there.");
        }

        CopyDir(source, dest);
        ChangeBackups.Note(backups ?? DataFolder.Backups, kind, note, DateTime.Now, [new ChangeEntry(dest, null, ChangeBackups.Stamp(dest), true)]);
        return dest;
    }

    /// <summary>The files <see cref="Install"/> copies, relative to <paramref name="source"/> (symlinked folders are skipped).</summary>
    public static IReadOnlyList<string> Files(string source) =>
        [.. Directory.EnumerateFiles(source).Select(f => Path.GetFileName(f)),
            .. Directory.EnumerateDirectories(source).Where(d => new DirectoryInfo(d).LinkTarget == null)
                .SelectMany(d => Files(d).Select(f => Path.GetFileName(d) + "/" + f))];

    /// <summary>Why a skill cannot be removed here, or null when it can.</summary>
    public static string? CannotRemove(Item skill) =>
        skill.Kind != "Skill" ? "Not a skill." :
        skill.Plugin != null ? "This skill ships inside a plugin. Remove the plugin instead." :
        skill.Bundled ? "This skill ships with the app itself." :
        skill.Level == "System" ? "System-level skills are managed by an administrator." : null;

    /// <summary>
    /// Moves the skill (its folder, or the .md file for flat layouts) into a new <c>skill-remove-…</c> folder in <paramref name="backups"/> (default: the app's
    /// backups folder) and records it, so History can put it back. Returns where it is now.
    /// </summary>
    public static string Remove(Item skill, ChangeNote note, string? backups = null)
    {
        if (CannotRemove(skill) is { } why)
        {
            throw new InvalidOperationException(why);
        }

        var folder = Path.GetFileName(skill.Path).Equals("SKILL.md", StringComparison.OrdinalIgnoreCase);
        var src = folder ? Path.GetDirectoryName(skill.Path)! : skill.Path;
        var when = DateTime.Now;
        var change = ChangeBackups.NewFolder(backups ?? DataFolder.Backups, ChangeKind.SkillRemove, when);
        var dest = Path.Combine(change, "1", Path.GetFileName(src));
        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
        if (folder)
        {
            MoveDir(src, dest);
        }
        else
        {
            File.Move(src, dest);
        }

        ChangeBackups.Record(change, ChangeKind.SkillRemove, note, when, [new ChangeEntry(src, "1/" + Path.GetFileName(src), null, folder)]);
        return dest;
    }

    private static void MoveDir(string src, string dest)
    {
        try { Directory.Move(src, dest); }
        catch (IOException) when (Path.GetPathRoot(src) != Path.GetPathRoot(dest))
        {
            CopyDir(src, dest);   // different volume: copy, then delete the original
            Directory.Delete(src, true);
        }
    }

    internal static void CopyDir(string src, string dest)
    {
        Directory.CreateDirectory(dest);
        foreach (var f in Directory.EnumerateFiles(src))
        {
            File.Copy(f, Path.Combine(dest, Path.GetFileName(f)));
        }

        foreach (var d in Directory.EnumerateDirectories(src))
        {
            if (new DirectoryInfo(d).LinkTarget == null)
            {
                CopyDir(d, Path.Combine(dest, Path.GetFileName(d)));   // skip symlinked folders
            }
        }
    }
}
