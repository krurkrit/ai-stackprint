// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// One line per step of an update (found, downloaded, restart asked, installing on quit, a failure) in logs/update.log of the data folder,
/// so a version that did not install can be traced. Only version numbers, the step and an error message: never a path, a token or settings. Kept under 128 KB.
/// </summary>
public static class UpdateLog
{
    private const long MaxBytes = 128 * 1024;

    public static string File => Path.Combine(DataFolder.Logs, "update.log");

    /// <param name="step">What happened, for example "Downloaded 0.8.1".</param>
    /// <param name="error">The failure, when there was one: its type and message only.</param>
    /// <param name="folder">Where update.log goes; the app data folder when null.</param>
    public static void Write(string step, Exception? error = null, string? folder = null)
    {
        folder ??= DataFolder.Logs;
        try
        {
            Directory.CreateDirectory(folder);
            var info = new FileInfo(Path.Combine(folder, "update.log"));
            if (info.Exists && info.Length > MaxBytes)
            {
                info.Delete();   // start over rather than grow without end
            }

            var why = error == null ? "" : $" · {error.GetType().Name}: {error.Message.ReplaceLineEndings(" ")}";
            System.IO.File.AppendAllText(info.FullName, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss zzz} · v{UpdateCheck.Label} · {step}{why}\n");
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }   // nowhere to write: the update goes on
    }
}
