// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// The command that continues a session in a terminal: go to the folder it was started in, then the app's own command (<see cref="AppDefinition.Resume"/>).
/// It is only ever copied, never run by AI Stackprint.
/// </summary>
public static class SessionResume
{
    /// <summary>The session's id, from its log's name (<c>&lt;id&gt;.jsonl</c>, <c>rollout-…-&lt;id&gt;.jsonl</c>); null when the name has none.</summary>
    public static string? Id(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        return name.Length >= 36 && Guid.TryParseExact(name[^36..], "D", out var id) && (name.Length == 36 || name[^37] == '-') ? id.ToString("D") : null;
    }

    /// <summary>
    /// The command, or null when it would not work: the app has none, the log's name holds no id, the folder is unknown or gone, or the session belongs to
    /// another sign-in whose folder is not known. An account you added gets its folder's variable set first, as the app looks only in the folder it names.
    /// </summary>
    public static string? Command(ProjectSession s, AppDefinition? app) =>
        app?.Resume is { Length: > 0 } resume && s.Account == null && Id(s.Path) is { } id && s.Folder is { } folder && !folder.Any(char.IsControl) && Directory.Exists(folder)
            ? $"{Account(app)}cd {Quoted(folder, OperatingSystem.IsWindows())}; {resume.Replace("{id}", id, StringComparison.Ordinal)}" : null;

    private static string Account(AppDefinition app)
    {
        if (app is not { AccountFolder: { } folder, Home.Variable: { Length: > 0 } variable })
        {
            return "";
        }

        var windows = OperatingSystem.IsWindows();
        return windows ? $"$env:{variable} = {Quoted(folder, true)}; " : $"export {variable}={Quoted(folder, false)}; ";
    }

    /// <summary>The folder comes from a log, so it is quoted so that nothing in it is run: single quotes, which PowerShell (it takes the curly ones too) and other shells read as plain text.</summary>
    internal static string Quoted(string folder, bool powerShell)
    {
        if (!powerShell)
        {
            return $"'{folder.Replace("'", "'\\''", StringComparison.Ordinal)}'";
        }

        return $"'{string.Concat(folder.Select(c => c is '\'' or '\u2018' or '\u2019' or '\u201A' or '\u201B' ? $"{c}{c}" : c.ToString()))}'";
    }
}
