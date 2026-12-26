// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Updates an app through its own command, only after the user confirmed a dialog that showed it. The command comes from the app's definition (apps.json), never from the saved
/// check result: the app's own <c>update.command</c>, else <c>npm install -g package@latest</c> for an app that was found as a global npm package. No shell is involved.
/// </summary>
public static class UpdateManager
{
    /// <summary>The command that updates this app, or null when there is none (an app with its own updater, or installed some way AI Stackprint does not drive).</summary>
    public static List<string>? Command(AppDefinition d, UpdateItem item)
    {
        var u = d.Update;
        if (u == null)
        {
            return null;
        }

        if (u.Command.Count > 0)
        {
            return u.Command.All(a => a.Length > 0) && NpmUpdates.PackageName().IsMatch(u.Command[0]) ? [.. u.Command] : null;
        }

        return item.Via == "npm" && u.Npm is { } package && NpmUpdates.PackageName().IsMatch(package) ? ["npm", "install", "-g", package + "@latest"] : null;
    }

    /// <summary>The command that updates a plugin through its app's own CLI (<c>pluginCommands.update</c>), or null when the app has none. The id is checked like an install's.</summary>
    public static List<string>? PluginCommand(AppDefinition d, string pluginId) =>
        d.PluginCommands is { Update.Count: > 0 } c ? PluginManager.Build(c.Update, pluginId, "user") : null;

    /// <summary>The command that updates a skill cloned with git: a fast-forward pull in its own folder (refused by git when it is not one).</summary>
    public static List<string> GitCommand(string folder) => ["git", "-C", folder, "pull", "--ff-only"];

    /// <summary>The command that updates a skill with the skills tool that installed it, for this user, without its questions; null for a name that is not a plain word.</summary>
    public static List<string>? ToolCommand(ToolSkill skill) => skill.SafeName ? ["npx", "-y", "skills", "update", skill.Name, "-g", "-y"] : null;

    /// <summary>Why a skill from the skills tool cannot be updated now, or null when it can. Read fresh, not from the saved check.</summary>
    public static string? CannotUpdate(ToolSkill skill) => skill.Copies ? "The skills tool keeps a copy of it in each app's folder and would rewrite them all: update it with the tool itself." : GitTree.Changes(skill) switch
    {
        null => "Its files cannot be compared with what was installed, so your own changes cannot be told apart.",
        0 => null,
        1 => "1 file was changed on this computer since it was installed.",
        var n => $"{n} files were changed on this computer since it was installed."
    };

    /// <summary>Why a cloned skill cannot be updated now (your own changes, an unreadable index), or null when it can. Read fresh, not from the saved check.</summary>
    public static string? CannotUpdate(string folder) => GitRepo.Read(folder) is not { } repo ? "The folder is no longer a git clone."
        : GitIndex.Changes(repo) switch
        {
            null => "Its git index cannot be read, so your own changes cannot be told apart.",
            0 => null,
            1 => "1 file has your own changes.",
            var n => $"{n} files have your own changes."
        };

    /// <summary>Copies a skill folder (hidden files too) into a new <c>skill-update-…</c> folder in <paramref name="backups"/> before an update; returns that folder.</summary>
    public static string Backup(string folder, string backups, DateTime when)
    {
        var change = ChangeBackups.NewFolder(backups, ChangeKind.SkillUpdate, when);
        ChangeBackups.Keep(folder.TrimEnd('/', '\\'), change, 1);
        return change;
    }

    /// <summary>Records the update in the folder <see cref="Backup"/> made, with what the skill folder holds now (after git, whatever it said), so History can put the old one back.</summary>
    public static bool Record(string change, string folder, ChangeNote note, IReadOnlyList<string> command, DateTime when)
    {
        var path = folder.TrimEnd('/', '\\');
        return ChangeBackups.Record(change, ChangeKind.SkillUpdate, note, when, [new ChangeEntry(path, "1/" + Path.GetFileName(path), ChangeBackups.Stamp(path), true)], command);
    }

    /// <summary>The command as shown in the confirm dialog.</summary>
    public static string Show(IReadOnlyList<string> command) => string.Join(' ', command);

    /// <summary>Runs <paramref name="command"/> (found on PATH) and returns its exit code and output.</summary>
    public static Task<(int Code, string Output)> Run(IReadOnlyList<string> command) => PluginManager.Run([.. command], null);
}
