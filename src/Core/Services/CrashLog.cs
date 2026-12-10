// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// Writes errors that would close the app (and errors in background work nobody waited for) to logs/crash.log in the data folder,
/// so a crash can be investigated. It only records: the app still closes as before. Kept under 256 KB.
/// </summary>
public static class CrashLog
{
    private const long MaxBytes = 256 * 1024;
    public static string File => Path.Combine(DataFolder.Logs, "crash.log");

    public static void Install()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Write("The app closed after this error", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) => Write("Background work failed (the app kept running)", e.Exception);
    }

    /// <summary>
    /// The error Avalonia throws when a pop-up closes while its controls are detached and the list of children shrinks under it (an index out of range
    /// inside the detach, reached from the pop-up's close). The pop-up is gone by then: the app can go on.
    /// </summary>
    public static bool IsPopupClose(Exception? e) =>
        e is ArgumentOutOfRangeException && e.StackTrace is { } s && s.Contains("Popup.CloseCore", StringComparison.Ordinal) && s.Contains("OnDetachedFromVisualTreeCore", StringComparison.Ordinal);

    /// <param name="folder">Where crash.log goes; the app data folder when null.</param>
    public static void Write(string what, Exception? e, string? folder)
    {
        folder ??= DataFolder.Logs;
        try
        {
            Directory.CreateDirectory(folder);
            var info = new FileInfo(Path.Combine(folder, "crash.log"));
            if (info.Exists && info.Length > MaxBytes)
            {
                info.Delete();   // start over rather than grow without end
            }

            System.IO.File.AppendAllText(info.FullName, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss zzz} · {what} · v{UpdateCheck.Label} · {Environment.OSVersion}\n{e}\n\n");
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }   // nowhere to write: nothing more to do while closing
    }

    public static void Write(string what, Exception? e) => Write(what, e, null);

    /// <summary>True once after crash.log gained an entry the user has not been told about.</summary>
    public static bool TakeNew(string? folder)
    {
        folder ??= DataFolder.Logs;
        string log = Path.Combine(folder, "crash.log"), seen = Path.Combine(folder, "crash.seen");
        try
        {
            if (!System.IO.File.Exists(log))
            {
                return false;
            }

            if (System.IO.File.Exists(seen) && System.IO.File.GetLastWriteTimeUtc(seen) >= System.IO.File.GetLastWriteTimeUtc(log))
            {
                return false;
            }

            System.IO.File.WriteAllText(seen, "");
            return true;
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { return false; }
    }

    public static bool TakeNew() => TakeNew(null);
}
