// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>
/// Installs a newer version of this app, only after Update now or Update (or with Update automatically on, after the daily check). Works for an installed copy
/// (the Setup.exe, .pkg); a portable copy, an AppImage or a build run from source has no installer to update, so <see cref="CanInstall"/> is false and the notice
/// only links to the release page. Asks GitHub only (release list, then the package); nothing about the user is sent. A downloaded package is installed by
/// Restart, or when the app quits (<see cref="ApplyOnQuit"/>); the app never restarts on its own.
/// </summary>
internal static class SelfUpdate
{
    /// <summary>The installer behind this; tests give it a fake.</summary>
    internal static IAppUpdater Updater { get; set; } = new VelopackUpdater();

    /// <summary>The project's GitHub page, where Velopack reads the release list and downloads the package.</summary>
    public static string Source => $"https://github.com/{UpdateCheck.Repo}";

    /// <summary>Test seam: a folder of Velopack packages (what <c>vpk pack</c> writes) to update from instead of GitHub. Set by the environment variable <c>AISTACKPRINT_UPDATE_SOURCE</c>; see docs/testing.md.</summary>
    public static string? LocalSource => Environment.GetEnvironmentVariable("AISTACKPRINT_UPDATE_SOURCE") is { Length: > 0 } d && Directory.Exists(d) ? d : null;

    /// <summary>This copy was put in place by the installer, so it can replace itself.</summary>
    public static bool CanInstall => Updater.CanInstall;

    /// <summary>The version downloaded in this run and not installed yet; null when none.</summary>
    public static Version? Downloaded { get; internal set; }

    /// <summary>The newer package's version for this copy; null when there is none.</summary>
    public static async Task<Version?> FindAsync()
    {
        var found = await Updater.FindAsync();
        UpdateLog.Write(found == null ? "Looked for an update: none found" : $"Found {found}");
        return found;
    }

    /// <summary>The earlier versions still published on GitHub, newest first.</summary>
    public static Task<IReadOnlyList<Version>> EarlierAsync() => Updater.EarlierAsync();

    /// <summary>Picks an earlier version's package for <see cref="DownloadAsync"/> (Go back); null when it is not published.</summary>
    public static Task<Version?> FindEarlierAsync(Version target) => Updater.FindEarlierAsync(target);

    /// <summary>Downloads the package <see cref="FindAsync()"/> found, reporting 0-100. Nothing changes on disk until <see cref="Restart"/> or quitting.</summary>
    public static async Task DownloadAsync(Version version, Action<int> progress, CancellationToken ct = default)
    {
        UpdateLog.Write($"Downloading {version}");
        try
        {
            await Updater.DownloadAsync(progress, ct);
        }
#pragma warning disable S2221 // Velopack reports a failed download as a plain System.Exception: it is logged and passed on
        catch (Exception e)
#pragma warning restore S2221
        {
            UpdateLog.Write($"Download of {version} failed", e);
            throw;
        }

        Downloaded = version;
        UpdateLog.Write($"Downloaded {version}: installs on Restart or when the app quits");
    }

    /// <summary>Closes the app, applies the downloaded package and starts the new version.</summary>
    public static void Restart()
    {
        Downloaded = null;   // the updater is started here: not again when the app ends
        UpdateLog.Write("Restart asked: handing over to the updater");
        Updater.Restart();
    }

    /// <summary>When the app ends (Program.Main, after the window's lifetime): installs a package downloaded in this run, without opening the app again.</summary>
    public static void ApplyOnQuit()
    {
        if (Downloaded == null)
        {
            return;
        }

        var version = Downloaded;
        Downloaded = null;
        try
        {
            UpdateLog.Write($"The app quit with {version} downloaded: starting the updater");
            Updater.ApplyOnExit();
        }
#pragma warning disable S2221 // Velopack reports a missing updater as a plain System.Exception: quitting goes on, and Velopack applies the package at the next start
        catch (Exception e)
#pragma warning restore S2221
        {
            UpdateLog.Write($"Could not start the updater for {version}", e);   // nothing to show: the window is gone
        }
    }
}
